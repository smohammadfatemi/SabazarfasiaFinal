using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class FollowUpsModel(PortalDbContext db) : PageModel
{
    public sealed record FollowUpRow(int CustomerId, string CustomerName, string Organization, string Phone,
        string OwnerId, string OwnerName, CrmCustomerStatus Status, DateTime? DueAtUtc,
        string? LastActivity, DateTime? LastActivityAtUtc);
    public IReadOnlyList<FollowUpRow> Rows { get; private set; } = [];
    public int OverdueCount { get; private set; }
    public int TodayCount { get; private set; }
    public int UpcomingCount { get; private set; }
    public int UnscheduledCount { get; private set; }
    public string Bucket { get; private set; } = "all";
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public int CustomerId { get; set; }
    [BindProperty] public string ResultNote { get; set; } = "";
    [BindProperty] public DateTime? NextFollowUpAt { get; set; }
    [BindProperty] public DateTime? RescheduledAt { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(string? bucket = "all", string? notice = null, string? error = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Bucket = bucket is "overdue" or "today" or "upcoming" or "unscheduled" ? bucket : "all";
        Notice = notice switch
        {
            "completed" => "نتیجه پیگیری ثبت شد و موعد بعدی به‌روزرسانی شد.",
            "rescheduled" => "موعد پیگیری جدید ثبت شد.",
            _ => null
        };
        Error = error switch
        {
            "invalid" => "شرح نتیجه باید حداقل ۳ نویسه باشد و تاریخ جدید حداکثر تا یک سال آینده باشد.",
            "notfound" => "مشتری در شرکت فعال پیدا نشد.",
            "forbidden" => "فقط مسئول پیگیری مشتری یا مدیر شرکت می‌تواند این مورد را تغییر دهد.",
            _ => null
        };

        var now = DateTime.UtcNow;
        var customers = db.CrmCustomers.AsNoTracking().Where(x => x.Status != CrmCustomerStatus.Inactive);
        OverdueCount = await customers.CountAsync(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now);
        TodayCount = await customers.CountAsync(x => x.NextFollowUpAt >= now.Date && x.NextFollowUpAt < now.Date.AddDays(1));
        UpcomingCount = await customers.CountAsync(x => x.NextFollowUpAt > now && x.NextFollowUpAt <= now.AddDays(7));
        UnscheduledCount = await customers.CountAsync(x => x.NextFollowUpAt == null);

        var query = from customer in customers
                    join owner in db.Users.AsNoTracking() on customer.OwnerUserId equals owner.Id into owners
                    from owner in owners.DefaultIfEmpty()
                    select new
                    {
                        Customer = customer,
                        Owner = owner,
                        LastActivity = db.CrmActivities.Where(a => a.CustomerId == customer.Id)
                            .OrderByDescending(a => a.OccurredAt).Select(a => a.Summary).FirstOrDefault(),
                        LastActivityAtUtc = db.CrmActivities.Where(a => a.CustomerId == customer.Id)
                            .OrderByDescending(a => a.OccurredAt).Select(a => (DateTime?)a.OccurredAt).FirstOrDefault()
                    };
        query = Bucket switch
        {
            "overdue" => query.Where(x => x.Customer.NextFollowUpAt != null && x.Customer.NextFollowUpAt <= now),
            "today" => query.Where(x => x.Customer.NextFollowUpAt >= now.Date && x.Customer.NextFollowUpAt < now.Date.AddDays(1)),
            "upcoming" => query.Where(x => x.Customer.NextFollowUpAt > now && x.Customer.NextFollowUpAt <= now.AddDays(7)),
            "unscheduled" => query.Where(x => x.Customer.NextFollowUpAt == null),
            _ => query
        };
        Rows = await query.OrderBy(x => x.Customer.NextFollowUpAt == null)
            .ThenBy(x => x.Customer.NextFollowUpAt).ThenBy(x => x.Customer.Name).Take(500)
            .Select(x => new FollowUpRow(x.Customer.Id, x.Customer.Name, x.Customer.Organization, x.Customer.Phone,
                x.Customer.OwnerUserId,
                x.Owner == null ? "کاربر نامشخص" :
                    (string.IsNullOrWhiteSpace(x.Owner.DisplayName) ? (x.Owner.UserName ?? "کاربر") : x.Owner.DisplayName),
                x.Customer.Status, x.Customer.NextFollowUpAt, x.LastActivity, x.LastActivityAtUtc))
            .ToListAsync();
        return Page();
    }

    private async Task<CrmCustomer?> FindAuthorizedCustomerAsync(int id)
    {
        var customer = await db.CrmCustomers.FirstOrDefaultAsync(x => x.Id == id);
        if (customer is null) return null;
        if (customer.OwnerUserId != UserId && !User.IsInRole("CompanyAdmin") && !User.IsInRole("SuperAdmin"))
            return null;
        return customer;
    }

    public async Task<IActionResult> OnPostCompleteAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        ResultNote = (ResultNote ?? "").Trim();
        var nowLocal = DateTime.Now;
        if (ResultNote.Length is < 3 or > 1000 ||
            (NextFollowUpAt.HasValue && (NextFollowUpAt.Value <= nowLocal || NextFollowUpAt.Value > nowLocal.AddYears(1))))
            return RedirectToPage(new { bucket = "all", error = "invalid" });
        var customer = await FindAuthorizedCustomerAsync(id);
        if (customer is null)
        {
            var exists = await db.CrmCustomers.AnyAsync(x => x.Id == id);
            return RedirectToPage(new { bucket = "all", error = exists ? "forbidden" : "notfound" });
        }
        var now = DateTime.UtcNow;
        customer.NextFollowUpAt = NextFollowUpAt?.ToUniversalTime();
        customer.UpdatedAt = now;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "پیگیری",
            Summary = ResultNote, OccurredAt = now, NextFollowUpAt = customer.NextFollowUpAt
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.followup.completed",
            Description = "نتیجه پیگیری مشتری ثبت شد.", EntityType = "CrmCustomer",
            EntityId = customer.Id.ToString(), OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { bucket = "all", notice = "completed" });
    }

    public async Task<IActionResult> OnPostRescheduleAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var nowLocal = DateTime.Now;
        if (!RescheduledAt.HasValue || RescheduledAt.Value <= nowLocal || RescheduledAt.Value > nowLocal.AddYears(1))
            return RedirectToPage(new { bucket = "all", error = "invalid" });
        var customer = await FindAuthorizedCustomerAsync(id);
        if (customer is null)
        {
            var exists = await db.CrmCustomers.AnyAsync(x => x.Id == id);
            return RedirectToPage(new { bucket = "all", error = exists ? "forbidden" : "notfound" });
        }
        var now = DateTime.UtcNow;
        customer.NextFollowUpAt = RescheduledAt.Value.ToUniversalTime();
        customer.UpdatedAt = now;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "تغییر موعد پیگیری",
            Summary = "موعد پیگیری مشتری مجدداً برنامه‌ریزی شد.",
            OccurredAt = now, NextFollowUpAt = customer.NextFollowUpAt
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.followup.rescheduled",
            Description = "موعد پیگیری مشتری تغییر کرد.", EntityType = "CrmCustomer",
            EntityId = customer.Id.ToString(), OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { bucket = "all", notice = "rescheduled" });
    }
}
