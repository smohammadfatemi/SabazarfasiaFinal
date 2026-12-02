using System.Security.Claims;
using System.Text;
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
        Notice = notice switch { "created" => "درخواست قیمت با شماره پیگیری مستقل ثبت شد.", "updated" => "وضعیت درخواست به‌روزرسانی شد.", _ => null };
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

}
