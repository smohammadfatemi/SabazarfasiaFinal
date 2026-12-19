using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class QuotationsModel(PortalDbContext db) : PageModel
{
    public sealed record RequestOption(int Id, string Number, string Purpose);
    public sealed record SupplierOption(int Id, string Code, string Name);
    public sealed record RfqRow(int Id, string Number, string RequestNumber, DateTime ClosingAt, ProcurementRfqStatus Status, int Invitations, int Quotations);
    public sealed record QuoteRow(int Id, string Supplier, string Number, string Currency, decimal Total, DateTime ReceivedAt, ProcurementQuotationStatus Status);
    public sealed record LineOption(int Id, int Number, string Description, string Unit, decimal Quantity);
    public sealed class QuoteLineInput
    {
        public int PurchaseRequestLineId { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? TaxAmount { get; set; }
        public decimal LeadTimeDays { get; set; }
        public string? TechnicalDeviation { get; set; }
    }

    public IReadOnlyList<RequestOption> ApprovedRequests { get; private set; } = [];
    public IReadOnlyList<SupplierOption> Suppliers { get; private set; } = [];
    public IReadOnlyList<SupplierOption> InvitedSuppliers { get; private set; } = [];
    public IReadOnlyList<RfqRow> Rfqs { get; private set; } = [];
    public IReadOnlyList<QuoteRow> Quotes { get; private set; } = [];
    public IReadOnlyList<LineOption> QuoteLines { get; private set; } = [];
    public string? Notice { get; private set; }
    public bool CanManage { get; private set; }

    [BindProperty] public int PurchaseRequestId { get; set; }
    [BindProperty] public DateTime ClosingAt { get; set; } = DateTime.Today.AddDays(7);
    [BindProperty] public List<int> SupplierIds { get; set; } = [];
    [BindProperty] public int RfqId { get; set; }
    [BindProperty] public string QuotationNumber { get; set; } = "";
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public DateTime? ValidUntil { get; set; }
    [BindProperty] public string? Notes { get; set; }
    [BindProperty] public List<QuoteLineInput> Lines { get; set; } = [];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private bool IsManager(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager";

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        var role = await RoleAsync();
        if (!IsManager(role)) return Forbid();
        CanManage = true;
        Notice = TempData["ProcurementRfqNotice"] as string;
        if (id.HasValue)
        {
            var rfq = await db.ProcurementRfqs.Include(x => x.Quotations).ThenInclude(x => x.Lines)
                .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id.Value);
            if (rfq is null) return NotFound();
            RfqId = rfq.Id;
            var invitedIds = rfq.Invitations.Select(x => x.SupplierId).ToArray();
            InvitedSuppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && invitedIds.Contains(x.Id)).OrderBy(x => x.LegalName).Select(x => new SupplierOption(x.Id, x.SupplierCode, x.LegalName)).ToListAsync();
            var prLines = await db.PurchaseRequestLines.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PurchaseRequestId == rfq.PurchaseRequestId)
                .OrderBy(x => x.LineNumber).ToListAsync();
            QuoteLines = prLines.Select(x => new LineOption(x.Id, x.LineNumber, x.ItemDescription, x.Unit, x.RequestedQuantity)).ToList();
            var supplierNames = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId)
                .ToDictionaryAsync(x => x.Id, x => x.LegalName);
            Quotes = rfq.Quotations.OrderBy(x => x.CreatedAtUtc).Select(q => new QuoteRow(q.Id, supplierNames.GetValueOrDefault(q.SupplierId, "â€”"), q.QuotationNumber, q.CurrencyCode,
                q.Lines.Sum(l => l.UnitPrice * (prLines.FirstOrDefault(p => p.Id == l.PurchaseRequestLineId)?.RequestedQuantity ?? 0) - (l.DiscountAmount ?? 0) + (l.TaxAmount ?? 0)), q.ReceivedAtUtc, q.Status)).ToList();
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        SupplierIds = (SupplierIds ?? []).Distinct().ToList();
        var request = await db.PurchaseRequests.Include(x => x.Lines).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PurchaseRequestId);
        if (request is null) return NotFound();
        if (request.Status != PurchaseRequestStatus.Approved || request.Lines.Count == 0)
            return await InvalidAsync("Only an approved purchase request with lines can enter RFQ.");
        if (ClosingAt.Date <= DateTime.Today || SupplierIds.Count < 2 || SupplierIds.Count > 50)
            return await InvalidAsync("Choose a future closing date and at least two active suppliers.");
        var suppliers = await db.ProcurementSuppliers.Where(x => x.CompanyId == CompanyId && x.IsActive && SupplierIds.Contains(x.Id)).ToListAsync();
        if (suppliers.Count != SupplierIds.Count) return await InvalidAsync("One or more selected suppliers are inactive or outside the active company.");
        if (await db.ProcurementRfqs.AnyAsync(x => x.CompanyId == CompanyId && x.PurchaseRequestId == PurchaseRequestId))
            return await InvalidAsync("An RFQ already exists for this purchase request.");
        var now = DateTime.UtcNow;
        var rfq = new ProcurementRfq {
            PurchaseRequestId = request.Id,
            RfqNumber = $"RFQ-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..28],
            IssuedAtUtc = now, ClosingAtUtc = DateTime.SpecifyKind(ClosingAt.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc),
            Status = ProcurementRfqStatus.Open, CreatedByUserId = UserId, CreatedAtUtc = now
        };
        foreach (var supplier in suppliers)
            rfq.Invitations.Add(new ProcurementRfqInvitation { CompanyId = CompanyId, SupplierId = supplier.Id, InvitedByUserId = UserId, InvitedAtUtc = now });
        db.ProcurementRfqs.Add(rfq);
        await db.SaveChangesAsync();
        TempData["ProcurementRfqNotice"] = $"RFQ {rfq.RfqNumber} created; {suppliers.Count} suppliers invited.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitQuotationAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        var rfq = await db.ProcurementRfqs.Include(x => x.Invitations).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == RfqId);
        if (rfq is null) return NotFound();
        if (rfq.Status != ProcurementRfqStatus.Open || rfq.ClosingAtUtc < DateTime.UtcNow)
            return await InvalidAsync("This RFQ is closed for quotation entry.");
        QuotationNumber = (QuotationNumber ?? "").Trim();
        CurrencyCode = (CurrencyCode ?? "IRR").Trim().ToUpperInvariant();
        Notes = Clean(Notes, 2000);
        Lines ??= [];
        if (Lines.Count == 0 || Lines.Count > 100 || QuotationNumber.Length is < 2 or > 80 ||
            CurrencyCode.Length != 3 || !CurrencyCode.All(char.IsAsciiLetter) ||
            (ValidUntil.HasValue && ValidUntil.Value.Date < DateTime.Today))
            return await InvalidAsync("Enter valid quotation details and line prices.");
        var requestLines = await db.PurchaseRequestLines.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PurchaseRequestId == rfq.PurchaseRequestId).ToListAsync();
        if (Lines.Count != requestLines.Count || Lines.Select(x => x.PurchaseRequestLineId).Distinct().Count() != requestLines.Count ||
            !requestLines.Select(x => x.Id).ToHashSet().SetEquals(Lines.Select(x => x.PurchaseRequestLineId)))
            return await InvalidAsync("The quotation must price every requested line exactly once.");
        if (Lines.Any(x => x.UnitPrice < 0 || x.UnitPrice > 1000000000000m || x.UnitPrice != decimal.Round(x.UnitPrice, 6) ||
            (x.DiscountAmount.HasValue && (x.DiscountAmount < 0 || x.DiscountAmount > 1000000000000m)) ||
            (x.TaxAmount.HasValue && (x.TaxAmount < 0 || x.TaxAmount > 1000000000000m)) ||
            x.LeadTimeDays < 0 || x.LeadTimeDays > 3650 || x.LeadTimeDays != decimal.Round(x.LeadTimeDays, 2)))
            return await InvalidAsync("Quotation line prices, tax, discount and lead times must be valid.");
        foreach (var quoteLine in Lines)
        {
            var requested = requestLines.Single(x => x.Id == quoteLine.PurchaseRequestLineId);
            var gross = quoteLine.UnitPrice * requested.RequestedQuantity;
            if ((quoteLine.DiscountAmount ?? 0m) > gross)
                return await InvalidAsync("A line discount cannot exceed its gross line amount.");
        }
        var existingCurrency = await db.ProcurementQuotations.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.RfqId == RfqId)
            .Select(x => x.CurrencyCode).FirstOrDefaultAsync();
        if (existingCurrency is not null && !string.Equals(existingCurrency, CurrencyCode, StringComparison.Ordinal))
            return await InvalidAsync("All quotations in one RFQ must use the same currency to allow a valid comparison.");
        if (await db.ProcurementQuotations.AnyAsync(x => x.CompanyId == CompanyId && x.RfqId == RfqId && x.QuotationNumber == QuotationNumber))
            return await InvalidAsync("Quotation number already exists for this RFQ.");
        var invited = rfq.Invitations.Select(x => x.SupplierId).ToList();
        var selectedSupplierIds = (SupplierIds ?? []).Distinct().ToList();
        var supplierId = selectedSupplierIds.Count == 1 ? selectedSupplierIds[0] : 0;
        if (supplierId == 0 || !invited.Contains(supplierId)) return await InvalidAsync("Select one invited supplier.");
        if (await db.ProcurementQuotations.AnyAsync(x => x.CompanyId == CompanyId && x.RfqId == RfqId && x.SupplierId == supplierId))
            return await InvalidAsync("This supplier already has a quotation for the RFQ.");
        var quote = new ProcurementQuotation {
            CompanyId = CompanyId, RfqId = RfqId, SupplierId = supplierId, QuotationNumber = QuotationNumber,
            CurrencyCode = CurrencyCode, ValidUntilUtc = ValidUntil.HasValue ? DateTime.SpecifyKind(ValidUntil.Value.Date, DateTimeKind.Utc) : null,
            Notes = Notes, RecordedByUserId = UserId, ReceivedAtUtc = DateTime.UtcNow, CreatedAtUtc = DateTime.UtcNow
        };
        foreach (var line in Lines)
            quote.Lines.Add(new ProcurementQuotationLine { CompanyId = CompanyId, PurchaseRequestLineId = line.PurchaseRequestLineId,
                UnitPrice = line.UnitPrice, DiscountAmount = line.DiscountAmount, TaxAmount = line.TaxAmount,
                LeadTimeDays = line.LeadTimeDays, TechnicalDeviation = Clean(line.TechnicalDeviation, 1000) });
        db.ProcurementQuotations.Add(quote);
        await db.SaveChangesAsync();
        TempData["ProcurementRfqNotice"] = "Supplier quotation recorded with all requested lines.";
        return RedirectToPage(new { id = RfqId });
    }

    public async Task<IActionResult> OnPostAwardAsync(int id, int quotationId, string? comment)
    {
        var role = await RoleAsync();
        if (!IsManager(role)) return Forbid();
        var rfq = await db.ProcurementRfqs.Include(x => x.Quotations).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (rfq is null) return NotFound();
        var pr = await db.PurchaseRequests.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == rfq.PurchaseRequestId);
        var quote = rfq.Quotations.SingleOrDefault(x => x.Id == quotationId && x.Status == ProcurementQuotationStatus.Submitted);
        if ((rfq.Status != ProcurementRfqStatus.Closed && !(rfq.Status == ProcurementRfqStatus.Open && rfq.ClosingAtUtc <= DateTime.UtcNow)) || quote is null || pr is null ||
            (quote.ValidUntilUtc.HasValue && quote.ValidUntilUtc.Value.Date < DateTime.UtcNow.Date) || rfq.CreatedByUserId == UserId || pr.RequesterUserId == UserId || pr.OwnerUserId == UserId || quote.RecordedByUserId == UserId)
            return await InvalidAsync("Award requires an open RFQ and an independent reviewer who did not create or record the request or quotation.");
        if (string.IsNullOrWhiteSpace(comment)) return await InvalidAsync("A documented evaluation rationale is required.");
        rfq.Status = ProcurementRfqStatus.Awarded;
        rfq.EvaluatedByUserId = UserId;
        rfq.EvaluatedAtUtc = DateTime.UtcNow;
        rfq.EvaluationComment = Clean(comment, 1000);
        foreach (var q in rfq.Quotations) q.Status = q.Id == quote.Id ? ProcurementQuotationStatus.Selected : ProcurementQuotationStatus.Rejected;
        await db.SaveChangesAsync();
        TempData["ProcurementRfqNotice"] = "Quotation selected. Purchase order creation is the next controlled step.";
        return RedirectToPage(new { id });
    }

    private async Task<bool> IsManagerAsync() => IsManager(await RoleAsync());
    private async Task LoadAsync()
    {
        var role = await RoleAsync();
        CanManage = IsManager(role);
        ApprovedRequests = await db.PurchaseRequests.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.Status == PurchaseRequestStatus.Approved)
            .OrderBy(x => x.RequiredByDate).Select(x => new RequestOption(x.Id, x.RequestNumber, x.Purpose)).Take(100).ToListAsync();
        Suppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive)
            .OrderBy(x => x.LegalName).Select(x => new SupplierOption(x.Id, x.SupplierCode, x.LegalName)).ToListAsync();
        Rfqs = await db.ProcurementRfqs.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new RfqRow(x.Id, x.RfqNumber, db.PurchaseRequests.Where(p => p.CompanyId == CompanyId && p.Id == x.PurchaseRequestId).Select(p => p.RequestNumber).FirstOrDefault() ?? "", x.ClosingAtUtc, x.Status, x.Invitations.Count, x.Quotations.Count)).Take(200).ToListAsync();
    }
    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        if (RfqId > 0) {
            var rfq = await db.ProcurementRfqs.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == RfqId);
            if (rfq is not null) QuoteLines = await db.PurchaseRequestLines.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PurchaseRequestId == rfq.PurchaseRequestId)
                .OrderBy(x => x.LineNumber).Select(x => new LineOption(x.Id, x.LineNumber, x.ItemDescription, x.Unit, x.RequestedQuantity)).ToListAsync();
        }
        await LoadAsync();
        return Page();
    }
    private static string? Clean(string? value, int max) { var s = value?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length, max)]; }
}