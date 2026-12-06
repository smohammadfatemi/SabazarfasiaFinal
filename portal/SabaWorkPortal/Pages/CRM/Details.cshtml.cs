using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public class DetailsModel(PortalDbContext db) : PageModel
{
    public sealed record CustomerHeader(int Id, string Name, string Organization, string Phone, string Email,
        CrmCustomerStatus Status, DateTime? NextFollowUpAt, string Notes);
    public sealed record ActivityRow(string ActivityType, string Summary, DateTime OccurredAt,
        DateTime? NextFollowUpAt, string UserName);
    public sealed record StaffOption(string Id, string DisplayName);
    public sealed record VoipCallRow(string CallerNumber, string CalledNumber, string? Extension,
        string Direction, string Disposition, DateTime StartedAtUtc, int DurationSeconds, string? RecordingReference);
    public sealed record PriceRequestRow(int Id, string TrackingCode, string Subject, decimal? Amount,
        string? CurrencyCode, CrmPriceRequestStatus Status, DateTime RequestedAtUtc, DateTime? ValidUntilUtc);

    public CustomerHeader? Customer { get; private set; }
    public IReadOnlyList<ActivityRow> Activities { get; private set; } = [];
    public IReadOnlyList<VoipCallRow> VoipCalls { get; private set; } = [];
    public IReadOnlyList<PriceRequestRow> PriceRequests { get; private set; } = [];
    public string? Error { get; private set; }
    public string? Notice { get; private set; }
    public IReadOnlyList<StaffOption> StaffOptions { get; private set; } = [];
    public string? AssignedOwnerId { get; private set; }
    public string? OwnerName { get; private set; }

    [BindProperty] public string ActivityType { get; set; } = "تماس";
    [BindProperty] public string Summary { get; set; } = "";
    [BindProperty] public DateTime? NextFollowUpAt { get; set; }
    [BindProperty] public string? OwnerUserId { get; set; }
    [BindProperty] public CrmCustomerStatus NewStatus { get; set; }
    [BindProperty] public string QuickOutcomeType { get; set; } = "answered";
    [BindProperty] public DateTime? QuickFollowUpAt { get; set; }
    [BindProperty] public string QuickOutcomeNote { get; set; } = "";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private static readonly string[] AllowedActivityTypes = ["تماس", "ایمیل", "جلسه", "مکاتبه", "پیام", "یادداشت"];
    private static readonly Dictionary<string, string> QuickOutcomeLabels = new(StringComparer.Ordinal) { ["answered"]="تماس موفق / صحبت انجام شد", ["no-answer"]="عدم پاسخ", ["price-request"]="درخواست قیمت", ["needs-follow-up"]="نیاز به پیگیری", ["converted"]="تبدیل به مشتری فعال" };

    public async Task<IActionResult> OnGetAsync(int id, string? error, string? notice)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();

        Error = error switch
        {
            "invalid" => "نوع یا شرح فعالیت معتبر نیست. شرح باید بین ۳ تا ۱۲۰۰ نویسه باشد.",
            "notfound" => "مشتری موردنظر پیدا نشد.",
            "owner-invalid" => "مسئول انتخاب‌شده معتبر نیست یا عضو شرکت نیست.",
            "status-invalid" => "وضعیت انتخاب‌شده معتبر نیست.",
            "followup-invalid" => "موعد پیگیری باید از زمان فعلی تا حداکثر یک سال آینده باشد.",
            _ => null
        };
        Notice = notice switch { "saved" => "فعالیت ثبت شد و سوابق مشتری به‌روزرسانی شد.", "owner-saved" => "مسئول پیگیری تغییر کرد و در تاریخچه ثبت شد.", "status-saved" => "وضعیت مشتری تغییر کرد و در تاریخچه ثبت شد.", "status-unchanged" => "وضعیت مشتری از قبل همین بود.", "owner-unchanged" => "این مشتری از قبل به همین کارشناس تخصیص یافته است.", "outcome-saved" => "نتیجه تماس ثبت شد و پرونده به‌روزرسانی شد.", _ => null };

        var customer = await db.CrmCustomers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerHeader(c.Id, c.Name, c.Organization, c.Phone, c.Email,
                c.Status, c.NextFollowUpAt, c.Notes))
            .FirstOrDefaultAsync();
        if (customer is null) return NotFound();
        Customer = customer;
        NewStatus = customer.Status;
        AssignedOwnerId = await db.CrmCustomers.AsNoTracking().Where(c => c.Id == id).Select(c => c.OwnerUserId).FirstOrDefaultAsync();
        StaffOptions = await (from membership in db.CompanyMemberships.AsNoTracking()
                             join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                             where membership.IsActive && membership.CompanyId == db.CurrentCompanyId
                             select new StaffOption(user.Id, string.IsNullOrWhiteSpace(user.DisplayName) ? (user.UserName ?? "کاربر") : user.DisplayName))
            .Distinct().OrderBy(x => x.DisplayName).ToListAsync();
        OwnerName = StaffOptions.FirstOrDefault(x => x.Id == AssignedOwnerId)?.DisplayName ?? "نامشخص";

        Activities = await (from activity in db.CrmActivities.AsNoTracking()
                            join user in db.Users.AsNoTracking() on activity.UserId equals user.Id into users
                            from user in users.DefaultIfEmpty()
                            where activity.CustomerId == id
                            orderby activity.OccurredAt descending
                            select new ActivityRow(activity.ActivityType, activity.Summary,
                                activity.OccurredAt, activity.NextFollowUpAt,
                                user == null || user.DisplayName == "" ? "کاربر" : user.DisplayName))
            .Take(100).ToListAsync();


        PriceRequests = await db.CrmPriceRequests.AsNoTracking()
            .Where(request => request.CustomerId == id)
            .OrderByDescending(request => request.RequestedAtUtc)
            .Take(50)
            .Select(request => new PriceRequestRow(request.Id, request.TrackingCode, request.Subject,
                request.Amount, request.CurrencyCode, request.Status, request.RequestedAtUtc, request.ValidUntilUtc))
            .ToListAsync();

        VoipCalls = await db.VoipCalls.AsNoTracking()
            .Where(call => call.CustomerId == id)
            .OrderByDescending(call => call.StartedAtUtc)
            .Take(50)
            .Select(call => new VoipCallRow(call.CallerNumber, call.CalledNumber, call.Extension,
                call.Direction, call.Disposition, call.StartedAtUtc, call.DurationSeconds, call.RecordingReference))
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!Enum.IsDefined(NewStatus)) return RedirectToPage(new { id, error = "status-invalid" });
        var customer = await db.CrmCustomers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound();
        if (customer.Status == NewStatus) return RedirectToPage(new { id, notice = "status-unchanged" });
        var previous = customer.Status;
        customer.Status = NewStatus;
        customer.UpdatedAt = DateTime.UtcNow;
        var label = (CrmCustomerStatus status) => status switch { CrmCustomerStatus.Lead => "سرنخ", CrmCustomerStatus.Active => "مشتری فعال", CrmCustomerStatus.Inactive => "غیرفعال", _ => "نامشخص" };
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "یادداشت",
            Summary = $"تغییر وضعیت مشتری از {label(previous)} به {label(NewStatus)}",
            OccurredAt = DateTime.UtcNow
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.customer.status.changed",
            Description = "وضعیت مشتری تغییر کرد.", EntityType = "CrmCustomer",
            EntityId = customer.Id.ToString(), OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "status-saved" });
    }

    public async Task<IActionResult> OnPostAssignOwnerAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var customer = await db.CrmCustomers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound();
        var newOwner = (OwnerUserId ?? "").Trim();
        if (newOwner.Length == 0 || !await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.UserId == newOwner && m.CompanyId == db.CurrentCompanyId && m.IsActive))
            return RedirectToPage(new { id, error = "owner-invalid" });
        var oldOwner = customer.OwnerUserId;
        if (string.Equals(oldOwner, newOwner, StringComparison.Ordinal))
            return RedirectToPage(new { id, notice = "owner-unchanged" });
        var now = DateTime.UtcNow;
        customer.OwnerUserId = newOwner;
        customer.UpdatedAt = now;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.customer.owner.changed",
            Description = "مسئول پیگیری مشتری تغییر کرد.",
            EntityType = "CrmCustomer", EntityId = customer.Id.ToString(), OccurredAt = now
        });
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "یادداشت",
            Summary = $"تغییر مسئول پیگیری از {oldOwner} به {newOwner}", OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "owner-saved" });
    }

    public async Task<IActionResult> OnPostQuickOutcomeAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        QuickOutcomeNote = (QuickOutcomeNote ?? "").Trim();
        if (!QuickOutcomeLabels.TryGetValue(QuickOutcomeType ?? "", out var label) || QuickOutcomeNote.Length > 500)
            return RedirectToPage(new { id, error = "invalid" });
        var validationNow = DateTime.Now;
        if (QuickFollowUpAt.HasValue && (QuickFollowUpAt.Value < validationNow || QuickFollowUpAt.Value > validationNow.AddYears(1)))
            return RedirectToPage(new { id, error = "followup-invalid" });
        var customer = await db.CrmCustomers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound();
        var now = DateTime.UtcNow;
        var summary = label + (QuickOutcomeNote.Length > 0 ? " — " + QuickOutcomeNote : "");
        db.CrmActivities.Add(new CrmActivity { CustomerId=customer.Id, UserId=UserId, ActivityType="تماس", Summary=summary, OccurredAt=now, NextFollowUpAt=QuickFollowUpAt });
        if (QuickFollowUpAt.HasValue) { customer.NextFollowUpAt=QuickFollowUpAt; customer.UpdatedAt=now; }
        if (QuickOutcomeType == "converted") { customer.Status=CrmCustomerStatus.Active; customer.UpdatedAt=now; }
        db.ActivityLogs.Add(new PortalActivityLog { UserId=UserId, ActionKey="crm.call.outcome.logged", Description="نتیجه تماس مشتری ثبت شد.", EntityType="CrmCustomer", EntityId=customer.Id.ToString(), OccurredAt=now });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice="outcome-saved" });
    }

    public async Task<IActionResult> OnPostAddActivityAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();

        ActivityType = (ActivityType ?? "").Trim();
        Summary = (Summary ?? "").Trim();
        if (!AllowedActivityTypes.Contains(ActivityType, StringComparer.Ordinal) ||
            Summary.Length is < 3 or > 1200)
            return RedirectToPage(new { id, error = "invalid" });
        var validationNow = DateTime.Now;
        if (NextFollowUpAt.HasValue && (NextFollowUpAt.Value < validationNow || NextFollowUpAt.Value > validationNow.AddYears(1)))
            return RedirectToPage(new { id, error = "followup-invalid" });

        var customer = await db.CrmCustomers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound();

        var now = DateTime.UtcNow;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id,
            UserId = UserId,
            ActivityType = ActivityType,
            Summary = Summary,
            OccurredAt = now,
            NextFollowUpAt = NextFollowUpAt
        });

        if (NextFollowUpAt.HasValue)
        {
            customer.NextFollowUpAt = NextFollowUpAt;
            customer.UpdatedAt = now;
        }

        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "crm.activity.created",
            Description = "فعالیت مشتری در CRM ثبت شد.",
            EntityType = "CrmCustomer",
            EntityId = customer.Id.ToString(),
            OccurredAt = now
        });

        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "saved" });
    }
}
