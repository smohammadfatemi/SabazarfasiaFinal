using System.Security.Claims;
using System.Text;
using System.Globalization;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public class PriceRequestsModel(PortalDbContext db) : PageModel
{
    public sealed record CustomerOption(int Id, string Name, string Organization);
    public sealed record RequestRow(int Id, string TrackingCode, string CustomerName, string Subject,
        decimal? Amount, string? CurrencyCode, CrmPriceRequestStatus Status, DateTime RequestedAtUtc, DateTime? ValidUntilUtc);
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];
    public IReadOnlyList<RequestRow> Requests { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public int CustomerId { get; set; }
    [BindProperty] public string Subject { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public decimal? Amount { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "";
    [BindProperty] public DateTime? ValidUntil { get; set; }
    [BindProperty] public CrmPriceRequestStatus InitialStatus { get; set; } = CrmPriceRequestStatus.Submitted;
    [BindProperty] public int RequestId { get; set; }
    [BindProperty] public CrmPriceRequestStatus NewStatus { get; set; }
    [BindProperty] public decimal? QuoteAmount { get; set; }
    [BindProperty] public string QuoteCurrencyCode { get; set; } = "";
    [BindProperty] public DateTime? QuoteValidUntil { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(int? customerId, string? notice, string? error)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Notice = TempData["PriceExcelNotice"] as string ?? (notice switch { "created" => "درخواست قیمت با شماره پیگیری مستقل ثبت شد.", "updated" => "وضعیت درخواست به‌روزرسانی شد.", _ => null });
        Error = error switch { "invalid" => "اطلاعات واردشده معتبر نیست؛ مشتری، عنوان، مبلغ و ارز را بررسی کنید.", "notfound" => "درخواست یا مشتری در شرکت فعلی پیدا نشد.", "transition" => "تغییر وضعیت انتخاب‌شده مجاز نیست.", "forbidden" => "فقط مسئول درخواست یا مدیر شرکت مجاز به مشاهده و تغییر این درخواست است.", _ => null };
        Customers = await db.CrmCustomers.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CustomerOption(x.Id, x.Name, x.Organization)).ToListAsync();
        if (customerId.HasValue && Customers.Any(x => x.Id == customerId.Value))
            CustomerId = customerId.Value;
        var canViewAllRequests = await CanManageAllRequestsAsync();
        var requestQuery = db.CrmPriceRequests.AsNoTracking();
        if (!canViewAllRequests)
            requestQuery = requestQuery.Where(request => request.OwnerUserId == UserId);

        Requests = await (from request in requestQuery
                          join customer in db.CrmCustomers.AsNoTracking()
                          on new { request.CompanyId, request.CustomerId } equals new { customer.CompanyId, CustomerId = customer.Id }
                          orderby request.RequestedAtUtc descending
                          select new RequestRow(request.Id, request.TrackingCode, customer.Name,
                              request.Subject, request.Amount, request.CurrencyCode, request.Status,
                              request.RequestedAtUtc, request.ValidUntilUtc))
            .Take(250).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Subject = (Subject ?? "").Trim();
        Description = (Description ?? "").Trim();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (Subject.Length is < 3 or > 160 || Description.Length > 4000 ||
            !Enum.IsDefined(InitialStatus) || InitialStatus is not (CrmPriceRequestStatus.Draft or CrmPriceRequestStatus.Submitted) ||
            (Amount.HasValue && (Amount.Value < 0 || Amount.Value > 9999999999999999.99m ||
                !System.Text.RegularExpressions.Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$"))) ||
            (!Amount.HasValue && CurrencyCode.Length > 0) ||
            (ValidUntil.HasValue && ValidUntil.Value.Date < DateTime.Now.Date))
            return RedirectToPage(new { error = "invalid" });

        var customer = await db.CrmCustomers.FirstOrDefaultAsync(x => x.Id == CustomerId);
        if (customer is null) return RedirectToPage(new { error = "notfound" });
        var now = DateTime.UtcNow;
        var tracking = $"PR-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        var request = new CrmPriceRequest
        {
            CustomerId = customer.Id, TrackingCode = tracking, OwnerUserId = UserId,
            CreatedByUserId = UserId, Subject = Subject, Description = Description,
            Amount = Amount, CurrencyCode = Amount.HasValue ? CurrencyCode : null,
            Status = InitialStatus, RequestedAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now,
            ValidUntilUtc = ValidUntil?.ToUniversalTime()
        };
        db.CrmPriceRequests.Add(request);
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "درخواست قیمت",
            Summary = $"ثبت درخواست قیمت {tracking}: {Subject}", OccurredAt = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.price-request.created",
            Description = "درخواست قیمت مستقل ثبت شد.", EntityType = "CrmPriceRequest",
            EntityId = tracking, OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "created" });
    }


    public async Task<IActionResult> OnPostIssueQuoteAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        QuoteCurrencyCode = (QuoteCurrencyCode ?? "").Trim().ToUpperInvariant();
        if (!QuoteAmount.HasValue || QuoteAmount.Value < 0 || QuoteAmount.Value > 9999999999999999.99m ||
            !System.Text.RegularExpressions.Regex.IsMatch(QuoteCurrencyCode, "^[A-Z]{3}$") ||
            !QuoteValidUntil.HasValue || QuoteValidUntil.Value <= DateTime.Now)
            return RedirectToPage(new { error = "invalid" });

        var request = await db.CrmPriceRequests.FirstOrDefaultAsync(x => x.Id == RequestId);
        if (request is null) return NotFound();
        if (!await CanManageRequestAsync(request)) return Forbid();
        if (request.Status is not (CrmPriceRequestStatus.Draft or CrmPriceRequestStatus.Submitted))
            return RedirectToPage(new { error = "transition" });

        var now = DateTime.UtcNow;
        request.Amount = QuoteAmount.Value;
        request.CurrencyCode = QuoteCurrencyCode;
        request.ValidUntilUtc = QuoteValidUntil.Value.ToUniversalTime();
        request.QuotedAtUtc = now;
        request.Status = CrmPriceRequestStatus.Quoted;
        request.UpdatedAtUtc = now;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = request.CustomerId, UserId = UserId, ActivityType = "درخواست قیمت",
            Summary = $"قیمت برای درخواست {request.TrackingCode} اعلام شد.", OccurredAt = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.price-request.quoted",
            Description = "مبلغ و اعتبار پیشنهاد قیمت ثبت شد.",
            EntityType = "CrmPriceRequest", EntityId = request.TrackingCode, OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "updated" });
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!Enum.IsDefined(NewStatus)) return RedirectToPage(new { error = "transition" });
        var request = await db.CrmPriceRequests.FirstOrDefaultAsync(x => x.Id == RequestId);
        if (request is null) return NotFound();
        if (!await CanManageRequestAsync(request)) return Forbid();
        var allowed = request.Status switch
        {
            CrmPriceRequestStatus.Draft => NewStatus is CrmPriceRequestStatus.Submitted or CrmPriceRequestStatus.Cancelled,
            CrmPriceRequestStatus.Submitted => NewStatus is CrmPriceRequestStatus.Quoted or CrmPriceRequestStatus.Cancelled,
            CrmPriceRequestStatus.Quoted => NewStatus is CrmPriceRequestStatus.Accepted or CrmPriceRequestStatus.Rejected or CrmPriceRequestStatus.Expired or CrmPriceRequestStatus.Cancelled,
            _ => false
        };
        if (!allowed) return RedirectToPage(new { error = "transition" });
        var now = DateTime.UtcNow;
        if (NewStatus == CrmPriceRequestStatus.Quoted)
        {
            if (!request.Amount.HasValue || string.IsNullOrWhiteSpace(request.CurrencyCode) ||
                !request.ValidUntilUtc.HasValue || request.ValidUntilUtc <= now)
                return RedirectToPage(new { error = "invalid" });
            request.QuotedAtUtc = now;
        }
        request.Status = NewStatus;
        request.UpdatedAtUtc = now;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = request.CustomerId, UserId = UserId, ActivityType = "درخواست قیمت",
            Summary = $"وضعیت درخواست {request.TrackingCode} به {NewStatus} تغییر کرد.", OccurredAt = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.price-request.status.changed",
            Description = $"وضعیت درخواست قیمت به {NewStatus} تغییر کرد.",
            EntityType = "CrmPriceRequest", EntityId = request.TrackingCode, OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "updated" });
    }
    private async Task<bool> CanManageAllRequestsAsync()
    {
        if (User.IsInRole("SuperAdmin")) return true;
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return false;
        return await db.CompanyMemberships.AsNoTracking().AnyAsync(m =>
            m.CompanyId == companyId && m.UserId == UserId && m.IsActive && m.Role == "CompanyAdmin");
    }

    private async Task<bool> CanManageRequestAsync(CrmPriceRequest request)
    {
        if (string.Equals(request.OwnerUserId, UserId, StringComparison.Ordinal)) return true;
        return await CanManageAllRequestsAsync();
    }



    [BindProperty] public IFormFile? PriceRequestsExcelFile { get; set; }

    public IActionResult OnGetTemplate()
    {
        if (db.CurrentCompanyId is null) return Forbid();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("درخواست‌ها");
        var headers = new[] { "شماره تماس مشتری", "عنوان درخواست", "شرح", "مبلغ", "ارز", "اعتبار تا", "وضعیت اولیه" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.Column(1).Style.NumberFormat.Format = "@";
        sheet.Column(6).Style.DateFormat.Format = "yyyy-mm-dd";
        sheet.SheetView.FreezeRows(1);
        sheet.Column(1).Width = 22; sheet.Column(2).Width = 32; sheet.Column(3).Width = 48;
        sheet.Column(4).Width = 20; sheet.Column(5).Width = 12; sheet.Column(6).Width = 18; sheet.Column(7).Width = 18;
        var guide = workbook.Worksheets.Add("راهنما");
        guide.Cell(1, 1).Value = "الگوی ورود گروهی درخواست قیمت";
        guide.Cell(2, 1).Value = "شماره تماس باید دقیقاً با شماره ثبت‌شده مشتری در CRM مطابقت داشته باشد و فقط یک مشتری با آن شماره وجود داشته باشد.";
        guide.Cell(3, 1).Value = "عنوان اجباری و بین ۳ تا ۱۶۰ نویسه؛ شرح حداکثر ۴۰۰۰ نویسه.";
        guide.Cell(4, 1).Value = "مبلغ اختیاری؛ در صورت ورود مبلغ، ارز سه‌حرفی انگلیسی مانند IRR یا EUR الزامی است.";
        guide.Cell(5, 1).Value = "وضعیت اولیه فقط Draft یا Submitted باشد؛ مقدار پیش‌فرض Submitted است.";
        guide.Cell(6, 1).Value = "حداکثر ۵۰۰۰ ردیف؛ درخواست‌های جدید به نام کاربر واردکننده ثبت می‌شوند.";
        guide.Column(1).Width = 115; guide.Style.Alignment.WrapText = true;
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "SabaWorkPortal-PriceRequests-Template.xlsx");
    }

    public async Task<IActionResult> OnPostImportExcelAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (PriceRequestsExcelFile is null || PriceRequestsExcelFile.Length == 0
            || !Path.GetExtension(PriceRequestsExcelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
            || PriceRequestsExcelFile.Length > 10 * 1024 * 1024)
        { TempData["PriceExcelNotice"] = "فایل .xlsx معتبر حداکثر ۱۰ مگابایت انتخاب کنید."; return RedirectToPage(); }

        var created = 0; var invalid = 0; var unresolved = 0;
        try
        {
            await using var stream = new MemoryStream();
            await PriceRequestsExcelFile.CopyToAsync(stream, cancellationToken);
            stream.Position = 0;
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet is null || sheet.Cell(1, 1).GetString().Trim() != "شماره تماس مشتری")
            { TempData["PriceExcelNotice"] = "ساختار فایل با الگوی نمونه درخواست قیمت مطابقت ندارد."; return RedirectToPage(); }
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            if (lastRow < 2 || lastRow > 5001)
            { TempData["PriceExcelNotice"] = "فایل باید بین ۱ تا ۵۰۰۰ ردیف اطلاعات داشته باشد."; return RedirectToPage(); }

            var parsed = new List<(int Row, string Phone, string Subject, string Description, decimal? Amount, string Currency, DateTime? ValidUntil, CrmPriceRequestStatus Status)>();
            for (var row = 2; row <= lastRow; row++)
            {
                var phone = sheet.Cell(row, 1).GetString().Trim();
                var subject = sheet.Cell(row, 2).GetString().Trim();
                var description = sheet.Cell(row, 3).GetString().Trim();
                var amountCell = sheet.Cell(row, 4);
                var currency = sheet.Cell(row, 5).GetString().Trim().ToUpperInvariant();
                var validCell = sheet.Cell(row, 6);
                var statusText = sheet.Cell(row, 7).GetString().Trim();
                if (new[] { phone, subject, description, currency, statusText }.All(string.IsNullOrWhiteSpace) && amountCell.IsEmpty() && validCell.IsEmpty()) continue;

                decimal? amount = null;
                if (!amountCell.IsEmpty())
                {
                    if (amountCell.TryGetValue<decimal>(out var numericAmount)) amount = numericAmount;
                    else if (decimal.TryParse(amountCell.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var textAmount)) amount = textAmount;
                    else { invalid++; continue; }
                }
                DateTime? validUntil = null;
                if (!validCell.IsEmpty())
                {
                    if (validCell.TryGetValue<DateTime>(out var date)) validUntil = date;
                    else if (DateTime.TryParse(validCell.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var textDate)) validUntil = textDate;
                    else { invalid++; continue; }
                }
                var status = CrmPriceRequestStatus.Submitted;
                if (!string.IsNullOrWhiteSpace(statusText)
                    && (!Enum.TryParse(statusText, true, out status) || status is not (CrmPriceRequestStatus.Draft or CrmPriceRequestStatus.Submitted)))
                { invalid++; continue; }

                if (phone.Length is < 2 or > 40 || subject.Length is < 3 or > 160 || description.Length > 4000
                    || (amount.HasValue && (amount.Value < 0 || amount.Value > 9999999999999999.99m
                        || !System.Text.RegularExpressions.Regex.IsMatch(currency, "^[A-Z]{3}$")))
                    || (!amount.HasValue && currency.Length > 0)
                    || (validUntil.HasValue && validUntil.Value.Date < DateTime.Now.Date))
                { invalid++; continue; }
                parsed.Add((row, phone, subject, description, amount, currency, validUntil, status));
            }

            var phoneKeys = parsed.Select(x => x.Phone).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var matches = new Dictionary<string, List<(int Id, string Name)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var chunk in phoneKeys.Chunk(500))
            {
                var found = await db.CrmCustomers.AsNoTracking().Where(x => chunk.Contains(x.Phone))
                    .Select(x => new { x.Id, x.Name, x.Phone }).ToListAsync(cancellationToken);
                foreach (var customer in found)
                {
                    if (!matches.TryGetValue(customer.Phone, out var list)) matches[customer.Phone] = list = [];
                    list.Add((customer.Id, customer.Name));
                }
            }

            var now = DateTime.UtcNow;
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (var row in parsed)
            {
                if (!matches.TryGetValue(row.Phone, out var customerMatches) || customerMatches.Count != 1)
                { unresolved++; continue; }
                var customer = customerMatches[0];
                var tracking = $"PR-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
                db.CrmPriceRequests.Add(new CrmPriceRequest
                {
                    CustomerId = customer.Id, TrackingCode = tracking, OwnerUserId = UserId, CreatedByUserId = UserId,
                    Subject = row.Subject, Description = row.Description, Amount = row.Amount,
                    CurrencyCode = row.Amount.HasValue ? row.Currency : null, Status = row.Status,
                    RequestedAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now,
                    ValidUntilUtc = row.ValidUntil?.ToUniversalTime()
                });
                db.CrmActivities.Add(new CrmActivity
                {
                    CustomerId = customer.Id, UserId = UserId, ActivityType = "درخواست قیمت",
                    Summary = $"ثبت درخواست قیمت {tracking}: {row.Subject}", OccurredAt = now
                });
                created++;
            }
            if (created > 0)
            {
                db.ActivityLogs.Add(new PortalActivityLog
                {
                    UserId = UserId, ActionKey = "crm.price-request.excel-imported",
                    Description = $"ورود Excel درخواست قیمت: {created} ثبت؛ {invalid} نامعتبر؛ {unresolved} مشتری نامشخص یا دارای شماره تکراری.",
                    EntityType = "CrmPriceRequestImport", EntityId = created.ToString(CultureInfo.InvariantCulture), OccurredAt = now
                });
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
        { TempData["PriceExcelNotice"] = "فایل Excel قابل خواندن نیست؛ از الگوی نمونه استفاده کنید."; return RedirectToPage(); }

        TempData["PriceExcelNotice"] = $"ورود درخواست قیمت پایان یافت؛ ثبت‌شده: {created}، مشتری نامشخص/مبهم: {unresolved}، ردیف نامعتبر: {invalid}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var canViewAll = await CanManageAllRequestsAsync();
        var query = db.CrmPriceRequests.AsNoTracking();
        if (!canViewAll) query = query.Where(x => x.OwnerUserId == UserId);
        var matchingRequests = await query.CountAsync(cancellationToken);
        if (matchingRequests > 50000)
            return BadRequest("تعداد درخواست‌های قیمت بیش از سقف ۵۰٬۰۰۰ ردیف خروجی است؛ لطفاً از فیلترهای محدودتر استفاده کنید تا فایل ناقص دریافت نکنید.");

        var rows = await (from request in query
                          join customer in db.CrmCustomers.AsNoTracking()
                          on new { request.CompanyId, request.CustomerId } equals new { customer.CompanyId, CustomerId = customer.Id }
                          orderby request.RequestedAtUtc descending
                          select new
                          {
                              request.TrackingCode, Customer = customer.Name, customer.Phone,
                              request.Subject, request.Description, request.Amount, request.CurrencyCode,
                              request.Status, request.RequestedAtUtc, request.ValidUntilUtc
                          }).ToListAsync(cancellationToken);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("درخواست قیمت");
        var headers = new[] { "شماره پیگیری", "مشتری", "شماره تماس", "عنوان", "شرح", "مبلغ", "ارز", "وضعیت", "تاریخ درخواست UTC", "اعتبار تا UTC" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < rows.Count; i++)
        {
            var r = i + 2; var x = rows[i];
            sheet.Cell(r, 1).Value = x.TrackingCode; sheet.Cell(r, 2).Value = x.Customer;
            sheet.Cell(r, 3).Value = x.Phone; sheet.Cell(r, 4).Value = x.Subject; sheet.Cell(r, 5).Value = x.Description;
            if (x.Amount.HasValue) sheet.Cell(r, 6).Value = x.Amount.Value;
            sheet.Cell(r, 7).Value = x.CurrencyCode ?? ""; sheet.Cell(r, 8).Value = x.Status.ToString();
            sheet.Cell(r, 9).Value = x.RequestedAtUtc;
            if (x.ValidUntilUtc.HasValue) sheet.Cell(r, 10).Value = x.ValidUntilUtc.Value;
            sheet.Cell(r, 9).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
            sheet.Cell(r, 10).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1); sheet.Columns().AdjustToContents(1, 60);
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SabaWorkPortal-PriceRequests-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

}
