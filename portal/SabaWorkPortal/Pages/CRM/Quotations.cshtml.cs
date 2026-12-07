using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class QuotationsModel(PortalDbContext db) : PageModel
{
    public sealed class LineInput
    {
        public string ProductGroup { get; set; } = "";
        public string ProductCode { get; set; } = "";
        public string Name { get; set; } = "";
        public string Unit { get; set; } = "Ø¹Ø¯Ø¯";
        public decimal Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal Fees { get; set; }
    }

    public sealed record RequestOption(int Id, string Code, string Customer, string Subject);
    public sealed record Row(int Id, string Number, string Customer, string Subject, decimal Total, string Currency, CrmQuotationStatus Status, DateTime Date);
    public IReadOnlyList<RequestOption> Requests { get; private set; } = [];
    public IReadOnlyList<Row> Rows { get; private set; } = [];
    public string? Message { get; private set; }

    [BindProperty] public int PriceRequestId { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "";
    [BindProperty] public int? ValidityDays { get; set; }
    [BindProperty] public int? ProductionLeadTimeDays { get; set; }
    [BindProperty] public string PaymentTerms { get; set; } = "";
    [BindProperty] public string DeliveryTerms { get; set; } = "";
    [BindProperty] public string CommercialNotes { get; set; } = "";
    [BindProperty] public List<LineInput> Lines { get; set; } = [new()];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(string? result = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Message = result == "created" ? "Ù¾ÛŒØ´â€ŒÙØ§Ú©ØªÙˆØ± Ø«Ø¨Øª Ø´Ø¯." : null;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$") ||
            Lines.Count is < 1 or > 100 ||
            (ValidityDays.HasValue && ValidityDays.Value is < 1 or > 3650) ||
            (ProductionLeadTimeDays.HasValue && ProductionLeadTimeDays.Value is < 0 or > 3650) ||
            PaymentTerms.Length > 2000 || DeliveryTerms.Length > 2000 || CommercialNotes.Length > 4000)
            return BadRequest("Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù¾ÛŒØ´â€ŒÙØ§Ú©ØªÙˆØ± Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

        var request = await db.CrmPriceRequests.FirstOrDefaultAsync(x => x.Id == PriceRequestId, ct);
        if (request is null) return NotFound();
        if (request.OwnerUserId != UserId && !User.IsInRole("CompanyAdmin") && !User.IsInRole("SuperAdmin"))
            return Forbid();
        if (request.Status is not (CrmPriceRequestStatus.Draft or CrmPriceRequestStatus.Submitted))
            return BadRequest("ÙˆØ¶Ø¹ÛŒØª Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø§Ø¬Ø§Ø²Ù‡ ØµØ¯ÙˆØ± Ù¾ÛŒØ´â€ŒÙØ§Ú©ØªÙˆØ± Ù†Ù…ÛŒâ€ŒØ¯Ù‡Ø¯.");

        var validLines = Lines.Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToList();
        if (validLines.Count is < 1 or > 100) return BadRequest("Ø­Ø¯Ø§Ù‚Ù„ ÛŒÚ© Ø±Ø¯ÛŒÙ Ú©Ø§Ù„Ø§ Ø§Ù„Ø²Ø§Ù…ÛŒ Ø§Ø³Øª.");
        var now = DateTime.UtcNow;
        var quotation = new CrmQuotation
        {
            DocumentNumber = $"TMP-{Guid.NewGuid():N}",
            PriceRequestId = request.Id,
            CustomerId = request.CustomerId,
            OwnerUserId = request.OwnerUserId,
            CreatedByUserId = UserId,
            IssuedAtUtc = now,
            ValidityDays = ValidityDays,
            ValidUntilUtc = ValidityDays.HasValue ? now.AddDays(ValidityDays.Value) : null,
            ProductionLeadTimeDays = ProductionLeadTimeDays,
            PaymentTerms = PaymentTerms.Trim(),
            DeliveryTerms = DeliveryTerms.Trim(),
            CommercialNotes = CommercialNotes.Trim(),
            CurrencyCode = CurrencyCode,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        for (var i = 0; i < validLines.Count; i++)
        {
            var line = validLines[i];
            if (line.Name.Length > 240 || line.ProductGroup.Length > 100 ||
                line.ProductCode.Length > 100 || line.Unit.Length is < 1 or > 32)
                return BadRequest("Ù…Ø´Ø®ØµØ§Øª Ø±Ø¯ÛŒÙ Ú©Ø§Ù„Ø§ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

            quotation.Lines.Add(new CrmQuotationLine
            {
                LineNumber = i + 1,
                ProductGroup = line.ProductGroup.Trim(),
                ProductCodeSnapshot = line.ProductCode.Trim(),
                ProductNameSnapshot = line.Name.Trim(),
                Unit = line.Unit.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                DiscountAmount = line.Discount,
                TaxAmount = line.Tax,
                FeesAmount = line.Fees
            });
        }

        try { CrmQuotationCalculator.Recalculate(quotation); }
        catch (ArgumentException) { return BadRequest("Ù…Ù‚Ø§Ø¯ÛŒØ± ØªØ¹Ø¯Ø§Ø¯ ÛŒØ§ Ù…Ø¨Ø§Ù„Øº Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³ØªÙ†Ø¯."); }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.CrmQuotations.Add(quotation);
        await db.SaveChangesAsync(ct);
        quotation.DocumentNumber = $"QT-{db.CurrentCompanyId.Value:D3}-{now:yyyyMMdd}-{quotation.Id:D6}";
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent
        {
            QuotationId = quotation.Id,
            Action = "Created",
            NewStatus = quotation.Status.ToString(),
            RevisionNumber = 1,
            ActorUserId = UserId,
            Details = "Created from price request",
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { result = "created" });
    }

    private async Task LoadAsync()
    {
        var canViewAll = User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
        var requestQuery = db.CrmPriceRequests.AsNoTracking()
            .Where(x => x.Status == CrmPriceRequestStatus.Draft || x.Status == CrmPriceRequestStatus.Submitted);
        if (!canViewAll) requestQuery = requestQuery.Where(x => x.OwnerUserId == UserId);

        Requests = await (from r in requestQuery
            join c in db.CrmCustomers.AsNoTracking()
                on new { r.CompanyId, r.CustomerId } equals new { c.CompanyId, CustomerId = c.Id }
            orderby r.RequestedAtUtc descending
            select new RequestOption(r.Id, r.TrackingCode, c.Name, r.Subject))
            .Take(250).ToListAsync();

        var quotationQuery = db.CrmQuotations.AsNoTracking();
        if (!canViewAll) quotationQuery = quotationQuery.Where(x => x.OwnerUserId == UserId);
        Rows = await (from q in quotationQuery
            join c in db.CrmCustomers.AsNoTracking()
                on new { q.CompanyId, q.CustomerId } equals new { c.CompanyId, CustomerId = c.Id }
            join r in db.CrmPriceRequests.AsNoTracking()
                on new { q.CompanyId, PriceRequestId = q.PriceRequestId } equals new { r.CompanyId, PriceRequestId = r.Id }
            orderby q.IssuedAtUtc descending
            select new Row(q.Id, q.DocumentNumber, c.Name, r.Subject, q.GrandTotal, q.CurrencyCode, q.Status, q.IssuedAtUtc))
            .Take(250).ToListAsync();
    }
}
