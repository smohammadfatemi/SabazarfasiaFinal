using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.CRM;

[Authorize(Roles = "SuperAdmin,CompanyAdmin")]
public class SalesReportModel(PortalDbContext db) : PageModel
{
    public sealed record StaffRow(string UserId, string Name, int Customers, int Activities,
        int Calls, int Meetings, int FollowUpsSet, int OverdueCustomers, int NoRecentActivity, int NewCustomers, int ImportedCalls, int AnsweredVoipCalls, int MissedVoipCalls, int ConvertedLeads, int PriceRequests);

    public IReadOnlyList<StaffRow> Staff { get; private set; } = [];
    public int Days { get; private set; } = 30;
    public int TotalCustomers { get; private set; }
    public int TotalActivities { get; private set; }
    public int OverdueCustomers { get; private set; }
    public int ActiveStaff { get; private set; }
    public int CustomersWithoutRecentActivity { get; private set; }
    public int NewCustomersInPeriod { get; private set; }
    public int LinkedImportedCallsInPeriod { get; private set; }
    public int LinkedAnsweredVoipCalls { get; private set; }
    public int LinkedMissedVoipCalls { get; private set; }
    public int ConvertedLeadsInPeriod { get; private set; }
    public int PriceRequestsInPeriod { get; private set; }
    public DateTime SinceUtc { get; private set; }

    public async Task<IActionResult> OnGetAsync(int days = 30)
    {
        if (db.CurrentCompanyId is null) return Forbid();
        Days = days is 7 or 30 or 90 ? days : 30;
        var now = DateTime.UtcNow;
        SinceUtc = now.AddDays(-Days);

        var activityStats = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= SinceUtc && x.OccurredAt <= now)
            .GroupBy(x => x.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Calls = g.Count(x => x.ActivityType == "تماس"),
                Meetings = g.Count(x => x.ActivityType == "جلسه"),
                FollowUps = g.Count(x => x.NextFollowUpAt != null)
            }).ToListAsync();

        var customerStats = await db.CrmCustomers.AsNoTracking()
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var newCustomerStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.CreatedAt >= SinceUtc && x.CreatedAt <= now)
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var importedCallStats = await db.VoipCalls.AsNoTracking()
            .Where(x => x.CustomerId != null && x.StartedAtUtc >= SinceUtc && x.StartedAtUtc <= now)
            .GroupBy(x => x.Customer!.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Answered = g.Count(x => x.Disposition == "ANSWERED"), Missed = g.Count(x => x.Disposition == "NO ANSWER" || x.Disposition == "BUSY" || x.Disposition == "FAILED" || x.Disposition == "CONGESTION" || x.Disposition == "CHANUNAVAIL") })
            .ToListAsync();

        var quickOutcomeStats = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= SinceUtc && x.OccurredAt <= now && x.ActivityType == "تماس")
            .GroupBy(x => x.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Converted = g.Count(x => x.Summary.StartsWith("تبدیل به مشتری فعال")),
                PriceRequests = g.Count(x => x.Summary.StartsWith("درخواست قیمت"))
            }).ToListAsync();

        var recentActivityCustomerIds = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= now.AddDays(-30) && x.OccurredAt <= now)
            .Select(x => x.CustomerId).Distinct().ToListAsync();

        var staleCustomerStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => !recentActivityCustomerIds.Contains(x.Id))
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var overdueStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now)
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        TotalCustomers = customerStats.Sum(x => x.Count);
        TotalActivities = activityStats.Sum(x => x.Count);
        OverdueCustomers = overdueStats.Sum(x => x.Count);
        CustomersWithoutRecentActivity = staleCustomerStats.Sum(x => x.Count);
        NewCustomersInPeriod = newCustomerStats.Sum(x => x.Count);
        LinkedImportedCallsInPeriod = importedCallStats.Sum(x => x.Count);
        LinkedAnsweredVoipCalls = importedCallStats.Sum(x => x.Answered);
        LinkedMissedVoipCalls = importedCallStats.Sum(x => x.Missed);
        ConvertedLeadsInPeriod = quickOutcomeStats.Sum(x => x.Converted);
        PriceRequestsInPeriod = quickOutcomeStats.Sum(x => x.PriceRequests);

        var ids = activityStats.Select(x => x.UserId)
            .Concat(customerStats.Select(x => x.UserId))
            .Concat(staleCustomerStats.Select(x => x.UserId))
            .Concat(newCustomerStats.Select(x => x.UserId))
            .Concat(importedCallStats.Select(x => x.UserId))
            .Concat(quickOutcomeStats.Select(x => x.UserId))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct().ToArray();

        var users = await db.Users.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.DisplayName, x.UserName })
            .ToDictionaryAsync(x => x.Id);

        var activityByUser = activityStats.ToDictionary(x => x.UserId);
        var customersByUser = customerStats.ToDictionary(x => x.UserId, x => x.Count);
        var overdueByUser = overdueStats.ToDictionary(x => x.UserId, x => x.Count);
        var staleByUser = staleCustomerStats.ToDictionary(x => x.UserId, x => x.Count);
        var newByUser = newCustomerStats.ToDictionary(x => x.UserId, x => x.Count);
        var importedCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Count);
        var answeredCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Answered);
        var missedCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Missed);
        var convertedByUser = quickOutcomeStats.ToDictionary(x => x.UserId, x => x.Converted);
        var priceRequestsByUser = quickOutcomeStats.ToDictionary(x => x.UserId, x => x.PriceRequests);

        Staff = ids.Select(id =>
        {
            users.TryGetValue(id, out var user);
            activityByUser.TryGetValue(id, out var activity);
            customersByUser.TryGetValue(id, out var customers);
            overdueByUser.TryGetValue(id, out var overdue);
            staleByUser.TryGetValue(id, out var stale);
            newByUser.TryGetValue(id, out var newCustomers);
            importedCallsByUser.TryGetValue(id, out var importedCalls);
            answeredCallsByUser.TryGetValue(id, out var answeredVoip);
            missedCallsByUser.TryGetValue(id, out var missedVoip);
            convertedByUser.TryGetValue(id, out var convertedLeads);
            priceRequestsByUser.TryGetValue(id, out var priceRequests);
            return new StaffRow(id,
                string.IsNullOrWhiteSpace(user?.DisplayName) ? (user?.UserName ?? "کاربر") : user.DisplayName,
                customers, activity?.Count ?? 0, activity?.Calls ?? 0, activity?.Meetings ?? 0,
                activity?.FollowUps ?? 0, overdue, stale, newCustomers, importedCalls, answeredVoip, missedVoip, convertedLeads, priceRequests);
        }).OrderByDescending(x => x.Activities).ThenByDescending(x => x.Customers).ToList();

        ActiveStaff = Staff.Count;
        return Page();
    }
}
