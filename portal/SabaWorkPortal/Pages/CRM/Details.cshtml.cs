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
    public sealed record VoipCallRow(string CallerNumber, string CalledNumber, string? Extension,
        string Direction, string Disposition, DateTime StartedAtUtc, int DurationSeconds, string? RecordingReference);

    public CustomerHeader? Customer { get; private set; }
    public IReadOnlyList<ActivityRow> Activities { get; private set; } = [];
    public IReadOnlyList<VoipCallRow> VoipCalls { get; private set; } = [];
    public string? Error { get; private set; }
    public string? Notice { get; private set; }

    [BindProperty] public string ActivityType { get; set; } = "تماس";
    [BindProperty] public string Summary { get; set; } = "";
    [BindProperty] public DateTime? NextFollowUpAt { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private static readonly string[] AllowedActivityTypes = ["تماس", "ایمیل", "جلسه", "مکاتبه", "پیام", "یادداشت"];

    public async Task<IActionResult> OnGetAsync(int id, string? error, string? notice)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();

        Error = error switch
        {
            "invalid" => "نوع یا شرح فعالیت معتبر نیست. شرح باید بین ۳ تا ۱۲۰۰ نویسه باشد.",
            "notfound" => "مشتری موردنظر پیدا نشد.",
            _ => null
        };
        Notice = notice == "saved" ? "فعالیت ثبت شد و سوابق مشتری به‌روزرسانی شد." : null;

        var customer = await db.CrmCustomers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerHeader(c.Id, c.Name, c.Organization, c.Phone, c.Email,
                c.Status, c.NextFollowUpAt, c.Notes))
            .FirstOrDefaultAsync();
        if (customer is null) return NotFound();
        Customer = customer;

        Activities = await (from activity in db.CrmActivities.AsNoTracking()
                            join user in db.Users.AsNoTracking() on activity.UserId equals user.Id into users
                            from user in users.DefaultIfEmpty()
                            where activity.CustomerId == id
                            orderby activity.OccurredAt descending
                            select new ActivityRow(activity.ActivityType, activity.Summary,
                                activity.OccurredAt, activity.NextFollowUpAt,
                                user == null || user.DisplayName == "" ? "کاربر" : user.DisplayName))
            .Take(100).ToListAsync();

        VoipCalls = await db.VoipCalls.AsNoTracking()
            .Where(call => call.CustomerId == id)
            .OrderByDescending(call => call.StartedAtUtc)
            .Take(50)
            .Select(call => new VoipCallRow(call.CallerNumber, call.CalledNumber, call.Extension,
                call.Direction, call.Disposition, call.StartedAtUtc, call.DurationSeconds, call.RecordingReference))
            .ToListAsync();

        return Page();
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
