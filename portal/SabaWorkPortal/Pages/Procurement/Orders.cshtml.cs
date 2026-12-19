using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class OrdersModel(PortalDbContext db) : PageModel
{
    public sealed record AwardedOption(int QuotationId, string RfqNumber, string Supplier, string QuotationNumber, string Currency, decimal Total);
    public sealed record OrderRow(int Id, string Number, string Supplier, string RfqNumber, PurchaseOrderStatus Status, DateTime CreatedAt, int Lines, decimal Total, string Currency);
    public IReadOnlyList<AwardedOption> AwardedQuotations { get; private set; } = [];
    public IReadOnlyList<OrderRow> Orders { get; private set; } = [];
    public bool CanManage { get; private set; }
    public string? Notice { get; private set; }
    [BindProperty] public int QuotationId { get; set; }
    [BindProperty] public DateTime? ExpectedDeliveryDate { get; set; }
    [BindProperty] public string? TermsAndConditions { get; set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private bool IsManager(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager";

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!IsManager(role)) return Forbid();
        CanManage = true;
        Notice = TempData["PurchaseOrderNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        var quote = await db.ProcurementQuotations.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == QuotationId && x.Status == ProcurementQuotationStatus.Selected);
        if (quote is null) return NotFound();
        var rfq = await db.ProcurementRfqs.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == quote.RfqId && x.Status == ProcurementRfqStatus.Awarded);
        if (rfq is null) return await InvalidAsync("A purchase order can only be created from an awarded RFQ.");
        if (await db.PurchaseOrders.AnyAsync(x => x.CompanyId == CompanyId && x.QuotationId == quote.Id))
            return await InvalidAsync("A purchase order already exists for the selected quotation.");
        if (quote.Lines.Count == 0) return await InvalidAsync("The selected quotation has no priced lines.");
        var requestLines = await db.PurchaseRequestLines.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PurchaseRequestId == rfq.PurchaseRequestId).ToDictionaryAsync(x => x.Id);
        if (quote.Lines.Any(x => !requestLines.ContainsKey(x.PurchaseRequestLineId)) || quote.Lines.Count != requestLines.Count)
            return await InvalidAsync("The selected quotation does not match every line of the approved purchase request.");
        if (ExpectedDeliveryDate.HasValue && ExpectedDeliveryDate.Value.Date < DateTime.Today)
            return await InvalidAsync("Expected delivery date cannot be in the past.");
        var now = DateTime.UtcNow;
        var order = new PurchaseOrder {
            RfqId = rfq.Id, QuotationId = quote.Id, SupplierId = quote.SupplierId, PurchaseRequestId = rfq.PurchaseRequestId,
            OrderNumber = $"PO-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27],
            Status = PurchaseOrderStatus.Draft, CreatedAtUtc = now, CreatedByUserId = UserId,
            ExpectedDeliveryAtUtc = ExpectedDeliveryDate.HasValue ? DateTime.SpecifyKind(ExpectedDeliveryDate.Value.Date, DateTimeKind.Utc) : null,
            TermsAndConditions = Clean(TermsAndConditions, 2000)
        };
        foreach (var quoteLine in quote.Lines.OrderBy(x => x.PurchaseRequestLineId))
        {
            var requestLine = requestLines[quoteLine.PurchaseRequestLineId];
            order.Lines.Add(new PurchaseOrderLine {
                CompanyId = CompanyId, PurchaseRequestLineId = requestLine.Id, QuotationLineId = quoteLine.Id,
                InventoryItemId = requestLine.InventoryItemId, ItemDescription = requestLine.ItemDescription, Unit = requestLine.Unit,
                OrderedQuantity = requestLine.RequestedQuantity, ReceivedQuantity = 0m, UnitPrice = quoteLine.UnitPrice, DiscountAmount = quoteLine.DiscountAmount ?? 0m, TaxAmount = quoteLine.TaxAmount ?? 0m,
                CurrencyCode = quote.CurrencyCode, TechnicalSpecification = requestLine.TechnicalSpecification,
                SpecificationRevision = requestLine.SpecificationRevision
            });
        }
        db.PurchaseOrders.Add(order);
        await db.SaveChangesAsync();
        TempData["PurchaseOrderNotice"] = $"Draft purchase order {order.OrderNumber} created. Independent issue approval is required.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostIssueAsync(int id)
    {
        var role = await RoleAsync();
        if (!IsManager(role)) return Forbid();
        var order = await db.PurchaseOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (order is null) return NotFound();
        var quote = await db.ProcurementQuotations.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.QuotationId);
        var rfq = await db.ProcurementRfqs.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.RfqId);
        var request = await db.PurchaseRequests.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.PurchaseRequestId);
        if (order.Status != PurchaseOrderStatus.Draft || order.Lines.Count == 0 || quote is null || rfq is null || request is null ||
            order.CreatedByUserId == UserId || quote.RecordedByUserId == UserId || rfq.CreatedByUserId == UserId ||
            rfq.EvaluatedByUserId == UserId || request.RequesterUserId == UserId || request.OwnerUserId == UserId)
            return await InvalidAsync("Issuing requires a complete draft and an independent approver who did not create or evaluate the source documents.");
        order.Status = PurchaseOrderStatus.Issued;
        order.IssuedByUserId = UserId;
        order.IssuedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["PurchaseOrderNotice"] = $"Purchase order {order.OrderNumber} issued. It is now eligible for goods receipt.";
        return RedirectToPage();
    }

    private async Task<bool> IsManagerAsync() => IsManager(await RoleAsync());
    private async Task LoadAsync()
    {
        var role = await RoleAsync();
        CanManage = IsManager(role);
        var selectedQuotes = await db.ProcurementQuotations.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Status == ProcurementQuotationStatus.Selected)
            .Select(x => new { x.Id, x.RfqId, x.SupplierId, x.QuotationNumber, x.CurrencyCode, x.Lines })
            .ToListAsync();
        var rfqIds = selectedQuotes.Select(x => x.RfqId).Distinct().ToArray();
        var rfqs = await db.ProcurementRfqs.AsNoTracking().Where(x => x.CompanyId == CompanyId && rfqIds.Contains(x.Id) && x.Status == ProcurementRfqStatus.Awarded)
            .ToDictionaryAsync(x => x.Id);
        var supplierIds = selectedQuotes.Select(x => x.SupplierId).Distinct().ToArray();
        var suppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && supplierIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.LegalName);
        var requestLineIds = selectedQuotes.SelectMany(x => x.Lines).Select(x => x.PurchaseRequestLineId).Distinct().ToArray();
        var quantities = await db.PurchaseRequestLines.AsNoTracking().Where(x => x.CompanyId == CompanyId && requestLineIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.RequestedQuantity);
        var existingQuoteIds = await db.PurchaseOrders.AsNoTracking().Where(x => x.CompanyId == CompanyId).Select(x => x.QuotationId).ToListAsync();
        AwardedQuotations = selectedQuotes.Where(x => rfqs.ContainsKey(x.RfqId) && !existingQuoteIds.Contains(x.Id) && suppliers.ContainsKey(x.SupplierId))
            .Select(x => new AwardedOption(x.Id, rfqs[x.RfqId].RfqNumber, suppliers[x.SupplierId], x.QuotationNumber, x.CurrencyCode,
                x.Lines.Sum(l => l.UnitPrice * quantities.GetValueOrDefault(l.PurchaseRequestLineId) - (l.DiscountAmount ?? 0m) + (l.TaxAmount ?? 0m))))
            .OrderBy(x => x.RfqNumber).ToList();
        var orderRows = await (from o in db.PurchaseOrders.AsNoTracking()
            join s in db.ProcurementSuppliers.AsNoTracking() on new { o.CompanyId, Id = o.SupplierId } equals new { s.CompanyId, s.Id }
            join r in db.ProcurementRfqs.AsNoTracking() on new { o.CompanyId, Id = o.RfqId } equals new { r.CompanyId, r.Id }
            select new { o.Id, o.OrderNumber, Supplier = s.LegalName, RfqNumber = r.RfqNumber, o.Status, o.CreatedAtUtc, o.Lines, o.QuotationId })
            .OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync();
        var currencies = await db.ProcurementQuotations.AsNoTracking().Where(x => x.CompanyId == CompanyId)
            .ToDictionaryAsync(x => x.Id, x => x.CurrencyCode);
        Orders = orderRows.Select(x => new OrderRow(x.Id, x.OrderNumber, x.Supplier, x.RfqNumber, x.Status, x.CreatedAtUtc,
            x.Lines.Count, x.Lines.Sum(l => l.UnitPrice * l.OrderedQuantity - l.DiscountAmount + l.TaxAmount), currencies.GetValueOrDefault(x.QuotationId, "IRR"))).ToList();
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        await LoadAsync();
        return Page();
    }
    private static string? Clean(string? value, int max) { var s = value?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length, max)]; }
}