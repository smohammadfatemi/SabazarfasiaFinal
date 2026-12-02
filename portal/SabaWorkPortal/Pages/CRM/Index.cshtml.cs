using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record CustomerRow(int Id, string Name, string Organization, string Phone, string Email, CrmCustomerStatus Status, DateTime? NextFollowUpAt, string PriorityLabel, string PriorityKey);
    public IReadOnlyList<CustomerRow> Customers { get; private set; } = [];
    public int PageNumber { get; private set; } = 1;
    public int PageSize { get; } = 25;
    public int MatchingCustomers { get; private set; }
    public int PageCount { get; private set; } = 1;
    public int TotalCustomers { get; private set; }
    public int LeadCustomers { get; private set; }
    public int ActiveCustomers { get; private set; }
    public int InactiveCustomers { get; private set; }
    public int CustomersNeedingAction { get; private set; }
    public int FollowUpsDue { get; private set; }
    public int FollowUpsNext7Days { get; private set; }
    public int MyFollowUpsDue { get; private set; }
    public int MyFollowUpsNext7Days { get; private set; }
    public int FollowUpsToday { get; private set; }
    public int CustomersWithoutActivity30Days { get; private set; }
    public bool TodayOnly { get; private set; }
    public bool StaleOnly { get; private set; }
    public bool UpcomingOnly { get; private set; }
    public bool MyCustomers { get; private set; }
    public string? Search { get; private set; }
    public CrmCustomerStatus? StatusFilter { get; private set; }
    public bool DueOnly { get; private set; }
    public bool NeedsActionOnly { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Organization { get; set; } = "";
    [BindProperty] public string Phone { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public CrmCustomerStatus Status { get; set; } = CrmCustomerStatus.Lead;
    [BindProperty] public DateTime? NextFollowUpAt { get; set; }
    [BindProperty] public string Notes { get; set; } = "";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(string? search, string? notice, CrmCustomerStatus? status, bool dueOnly = false, bool upcomingOnly = false, bool myCustomers = false, bool todayOnly = false, bool staleOnly = false, bool needsActionOnly = false, int page = 1)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Search = (search ?? "").Trim();
        if (Search.Length > 80) Search = Search[..80];
        StatusFilter = status.HasValue && Enum.IsDefined(status.Value) ? status : null;
        DueOnly = dueOnly;
        UpcomingOnly = upcomingOnly;
        MyCustomers = myCustomers;
        TodayOnly = todayOnly;
        StaleOnly = staleOnly;
        NeedsActionOnly = needsActionOnly;
        PageNumber = Math.Max(1, page);
        if (DueOnly && (UpcomingOnly || TodayOnly)) { UpcomingOnly = false; TodayOnly = false; }
        if (UpcomingOnly && TodayOnly) TodayOnly = false;
        Notice = notice switch { "saved" => "مشتری ثبت شد.", "invalid" => "اطلاعات مشتری نامعتبر است؛ طول فیلدها و ایمیل را بررسی کنید.", "followup-invalid" => "موعد پیگیری باید از زمان فعلی تا حداکثر یک سال آینده باشد.", _ => null };
        var query = db.CrmCustomers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(c => c.Name.Contains(Search) || c.Organization.Contains(Search) || c.Phone.Contains(Search) || c.Email.Contains(Search));
        if (StatusFilter.HasValue)
            query = query.Where(c => c.Status == StatusFilter.Value);
        if (MyCustomers)
            query = query.Where(c => c.OwnerUserId == UserId);
        var nowUtc = DateTime.UtcNow;
        if (DueOnly)
            query = query.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt <= nowUtc);
        if (UpcomingOnly)
            query = query.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt > nowUtc && c.NextFollowUpAt <= nowUtc.AddDays(7));
        if (TodayOnly)
            query = query.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt >= nowUtc.Date && c.NextFollowUpAt < nowUtc.Date.AddDays(1));
        if (StaleOnly)
            query = query.Where(c => !db.CrmActivities.Any(a => a.CustomerId == c.Id && a.OccurredAt >= nowUtc.AddDays(-30) && a.OccurredAt <= nowUtc));
        if (NeedsActionOnly)
            query = query.Where(c => c.Status != CrmCustomerStatus.Inactive && (c.NextFollowUpAt == null || c.NextFollowUpAt <= nowUtc));
        TotalCustomers = await db.CrmCustomers.CountAsync();
        LeadCustomers = await db.CrmCustomers.CountAsync(c => c.Status == CrmCustomerStatus.Lead);
        ActiveCustomers = await db.CrmCustomers.CountAsync(c => c.Status == CrmCustomerStatus.Active);
        InactiveCustomers = await db.CrmCustomers.CountAsync(c => c.Status == CrmCustomerStatus.Inactive);
        CustomersNeedingAction = await db.CrmCustomers.CountAsync(c => c.Status != CrmCustomerStatus.Inactive && (c.NextFollowUpAt == null || c.NextFollowUpAt <= nowUtc));
        FollowUpsDue = await db.CrmCustomers.CountAsync(c => c.NextFollowUpAt != null && c.NextFollowUpAt <= nowUtc);
        FollowUpsNext7Days = await db.CrmCustomers.CountAsync(c => c.NextFollowUpAt != null && c.NextFollowUpAt > nowUtc && c.NextFollowUpAt <= nowUtc.AddDays(7));
        MyFollowUpsDue = await db.CrmCustomers.CountAsync(c => c.OwnerUserId == UserId && c.NextFollowUpAt != null && c.NextFollowUpAt <= nowUtc);
        MyFollowUpsNext7Days = await db.CrmCustomers.CountAsync(c => c.OwnerUserId == UserId && c.NextFollowUpAt != null && c.NextFollowUpAt > nowUtc && c.NextFollowUpAt <= nowUtc.AddDays(7));
        FollowUpsToday = await db.CrmCustomers.CountAsync(c => c.NextFollowUpAt != null && c.NextFollowUpAt >= nowUtc.Date && c.NextFollowUpAt < nowUtc.Date.AddDays(1));
        CustomersWithoutActivity30Days = await db.CrmCustomers.CountAsync(c => !db.CrmActivities.Any(a => a.CustomerId == c.Id && a.OccurredAt >= nowUtc.AddDays(-30) && a.OccurredAt <= nowUtc));
        MatchingCustomers = await query.CountAsync();
        PageCount = Math.Max(1, (int)Math.Ceiling(MatchingCustomers / (double)PageSize));
        PageNumber = Math.Min(PageNumber, PageCount);
        var rows = await query.OrderBy(c => c.NextFollowUpAt == null).ThenBy(c => c.NextFollowUpAt).ThenByDescending(c => c.UpdatedAt)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize)
            .Select(c => new { c.Id, c.Name, c.Organization, c.Phone, c.Email, c.Status, c.NextFollowUpAt }).ToListAsync();
        Customers = rows.Select(c =>
        {
            var priorityKey = c.NextFollowUpAt.HasValue && c.NextFollowUpAt.Value <= nowUtc ? "overdue"
                : c.NextFollowUpAt.HasValue && c.NextFollowUpAt.Value.Date == nowUtc.Date ? "today"
                : c.NextFollowUpAt.HasValue ? "scheduled" : "none";
            var priorityLabel = priorityKey switch { "overdue" => "عقب‌افتاده", "today" => "امروز", "scheduled" => "زمان‌بندی‌شده", _ => "بدون موعد" };
            return new CustomerRow(c.Id,c.Name,c.Organization,c.Phone,c.Email,c.Status,c.NextFollowUpAt,priorityLabel,priorityKey);
        }).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Name = (Name ?? "").Trim(); Organization = (Organization ?? "").Trim();
        Phone = (Phone ?? "").Trim(); Email = (Email ?? "").Trim(); Notes = (Notes ?? "").Trim();
        var validationNow = DateTime.Now;
        if (NextFollowUpAt.HasValue && (NextFollowUpAt.Value < validationNow || NextFollowUpAt.Value > validationNow.AddYears(1)))
            return RedirectToPage(new { notice = "followup-invalid" });
        if (Name.Length is < 2 or > 120 || Organization.Length > 120 || Phone.Length > 40 || Email.Length > 160 || Notes.Length > 2000 || !Enum.IsDefined(Status) || (Email.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(Email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")))
            return RedirectToPage(new { notice = "invalid" });
        var now = DateTime.UtcNow;
        db.CrmCustomers.Add(new CrmCustomer { Name=Name, Organization=Organization, Phone=Phone, Email=Email, Status=Status, NextFollowUpAt=NextFollowUpAt, Notes=Notes, OwnerUserId=UserId, CreatedAt=now, UpdatedAt=now });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "saved" });
    }
}
