using System.Globalization;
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
        public string Name { get; set; } = "";
        public string ProductGroup { get; set; } = "";
        public string ProductCode { get; set; } = "";
        public string Description { get; set; } = "";
        public string Unit { get; set; } = "عدد";
        public decimal Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal Fees { get; set; }
    }

    public sealed record RequestOption(int Id, string Code, string Customer, string Subject);
    public sealed record Row(int Id, string Number, string Customer, string Subject, decimal Total,
        string Currency, CrmQuotationStatus Status, DateTime Date)
    {
        public string PersianDate
        {
            get
            {
                var local = Date.ToLocalTime();
                var calendar = new PersianCalendar();
                return $"{calendar.GetYear(local):0000}/{calendar.GetMonth(local):00}/{calendar.GetDayOfMonth(local):00}";
            }
        }

        public string StatusLabel => Status switch
        {
            CrmQuotationStatus.Draft => "پیش‌نویس",
            CrmQuotationStatus.PendingCommercialApproval => "در انتظار تأیید تجاری",
            CrmQuotationStatus.PendingFinanceApproval => "در انتظار تأیید مالی",
            CrmQuotationStatus.Approved => "تأییدشده",
            CrmQuotationStatus.Rejected => "ردشده",
            CrmQuotationStatus.Superseded => "جایگزین‌شده",
            _ => Status.ToString()
        };
    }

    public IReadOnlyList<RequestOption> Requests { get; private set; } = [];
    public IReadOnlyList<Row> Rows { get; private set; } = [];
    public string? Message { get; private set; }
    [BindProperty] public int PriceRequestId { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "";
    [BindProperty] public int? ValidityDays { get; set; }
    [BindProperty] public int? ProductionLeadTimeDays { get; set; }
    [BindProperty] public string BuyerContact { get; set; } = "";
    [BindProperty] public string PaymentTerms { get; set; } = "";
    [BindProperty] public string DeliveryTerms { get; set; } = "";
    [BindProperty] public string CommercialNotes { get; set; } = "";
    [BindProperty] public List<LineInput> Lines { get; set; } = [new()];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool CanManage => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");

    public async Task<IActionResult> OnGetProductSearchAsync(string? term, CancellationToken ct = default)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        term = (term ?? "").Trim();
        if (term.Length < 2) return new JsonResult(Array.Empty<object>());
        if (term.Length > 80) term = term[..80];

        var products = await db.InventoryItems.AsNoTracking()
            .Where(item => item.CompanyId == companyId && item.IsActive &&
                (item.Sku.StartsWith(term) || item.Name.Contains(term)))
            .OrderBy(item => item.Sku.StartsWith(term) ? 0 : 1)
            .ThenBy(item => item.Name)
            .Take(30)
            .Select(item => new { sku = item.Sku, name = item.Name, unit = item.Unit })
            .ToListAsync(ct);
        return new JsonResult(products);
    }

    public async Task<IActionResult> OnGetAsync(string? result = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Message = result == "created" ? "پیش‌فاکتور با موفقیت ثبت شد." : null;
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        BuyerContact = (BuyerContact ?? "").Trim();
        PaymentTerms = (PaymentTerms ?? "").Trim();
        DeliveryTerms = (DeliveryTerms ?? "").Trim();
        CommercialNotes = (CommercialNotes ?? "").Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$"))
            ModelState.AddModelError(nameof(CurrencyCode), "کد ارز باید سه حرف لاتین باشد.");
        if (Lines.Count is < 1 or > 100)
            ModelState.AddModelError(nameof(Lines), "تعداد ردیف‌ها باید بین ۱ تا ۱۰۰ باشد.");
        if (ValidityDays is < 1 or > 3650 || ProductionLeadTimeDays is < 0 or > 3650 ||
            BuyerContact.Length > 160 || PaymentTerms.Length > 500 || DeliveryTerms.Length > 500 || CommercialNotes.Length > 4000)
            ModelState.AddModelError(string.Empty, "یکی از مشخصات عمومی پیش‌فاکتور معتبر نیست.");

        var validLines = Lines.Where(line => !string.IsNullOrWhiteSpace(line.Name)).ToList();
        if (validLines.Count is < 1 or > 100)
            ModelState.AddModelError(nameof(Lines), "حداقل یک ردیف کالا وارد کنید.");
        foreach (var line in validLines)
        {
            if (line.Name.Trim().Length > 200 || line.ProductGroup.Trim().Length > 100 ||
                line.ProductCode.Trim().Length > 100 || line.Description.Trim().Length > 2000 ||
                line.Unit.Trim().Length is < 1 or > 40)
                ModelState.AddModelError(nameof(Lines), "طول یا واحد یکی از ردیف‌های کالا معتبر نیست.");
        }
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        var request = await db.CrmPriceRequests.AsNoTracking()
            .FirstOrDefaultAsync(item => item.CompanyId == companyId && item.Id == PriceRequestId, ct);
        if (request is null) return NotFound();
        if (!CanManage && request.OwnerUserId != UserId) return Forbid();
        if (request.Status is not (CrmPriceRequestStatus.Draft or CrmPriceRequestStatus.Submitted))
            return BadRequest("وضعیت درخواست قیمت اجازه صدور پیش‌فاکتور نمی‌دهد.");

        var now = DateTime.UtcNow;
        var quotation = new CrmQuotation
        {
            CompanyId = companyId,
            DocumentNumber = "TMP-" + Guid.NewGuid().ToString("N"),
            PriceRequestId = request.Id,
            CustomerId = request.CustomerId,
            OwnerUserId = request.OwnerUserId,
            CreatedByUserId = UserId,
            BuyerContact = BuyerContact,
            CurrencyCode = CurrencyCode,
            IssueDateUtc = now,
            ValidUntilUtc = ValidityDays.HasValue ? now.AddDays(ValidityDays.Value) : null,
            ProductionLeadTimeDays = ProductionLeadTimeDays,
            PaymentTerms = PaymentTerms,
            DeliveryTerms = DeliveryTerms,
            CommercialNotes = CommercialNotes,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        for (var index = 0; index < validLines.Count; index++)
        {
            var input = validLines[index];
            quotation.Lines.Add(new CrmQuotationLine
            {
                CompanyId = companyId,
                LineNumber = index + 1,
                ProductGroup = input.ProductGroup.Trim(),
                ProductCode = string.IsNullOrWhiteSpace(input.ProductCode) ? null : input.ProductCode.Trim(),
                ProductNameSnapshot = input.Name.Trim(),
                Description = input.Description.Trim(),
                Unit = input.Unit.Trim(),
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                DiscountAmount = input.Discount,
                TaxAmount = input.Tax,
                FeesAmount = input.Fees
            });
        }
        try
        {
            CrmQuotationCalculator.Recalculate(quotation);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(nameof(Lines), exception.Message);
            await LoadAsync(companyId, ct);
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.CrmQuotations.Add(quotation);
        await db.SaveChangesAsync(ct);
        quotation.DocumentNumber = $"QT-{companyId:D3}-{now:yyyyMMdd}-{quotation.Id:D6}";
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent
        {
            CompanyId = companyId,
            QuotationId = quotation.Id,
            ActorUserId = UserId,
            ActionKey = "Created",
            NewStatus = quotation.Status,
            RevisionNumber = quotation.RevisionNumber,
            OccurredAtUtc = now,
            Details = "Created from price request"
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { result = "created" });
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        var requestQuery = db.CrmPriceRequests.AsNoTracking()
            .Where(item => item.CompanyId == companyId &&
                (item.Status == CrmPriceRequestStatus.Draft || item.Status == CrmPriceRequestStatus.Submitted));
        if (!CanManage) requestQuery = requestQuery.Where(item => item.OwnerUserId == UserId);
        Requests = await (from request in requestQuery
            join customer in db.CrmCustomers.AsNoTracking()
                on new { request.CompanyId, CustomerId = request.CustomerId } equals new { customer.CompanyId, CustomerId = customer.Id }
            orderby request.RequestedAtUtc descending
            select new RequestOption(request.Id, request.TrackingCode, customer.Name, request.Subject))
            .Take(250).ToListAsync(ct);

        var quotationQuery = db.CrmQuotations.AsNoTracking().Where(item => item.CompanyId == companyId);
        if (!CanManage) quotationQuery = quotationQuery.Where(item => item.OwnerUserId == UserId);
        Rows = await quotationQuery.OrderByDescending(item => item.IssueDateUtc).Take(250)
            .Select(item => new Row(item.Id, item.DocumentNumber,
                db.CrmCustomers.Where(customer => customer.CompanyId == companyId && customer.Id == item.CustomerId)
                    .Select(customer => customer.Name).FirstOrDefault() ?? "",
                item.PriceRequestId.HasValue
                    ? db.CrmPriceRequests.Where(request => request.CompanyId == companyId && request.Id == item.PriceRequestId.Value)
                        .Select(request => request.Subject).FirstOrDefault() ?? ""
                    : "",
                item.GrandTotal, item.CurrencyCode, item.Status, item.IssueDateUtc))
            .ToListAsync(ct);
    }
}