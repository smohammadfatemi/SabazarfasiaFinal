using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class AnalyticsModel(PortalDbContext db) : PageModel
{
    private static readonly string[] PersianMonths =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];

    public string CompanyName { get; private set; } = "";
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int OnLeaveCount { get; private set; }
    public int SuspendedCount { get; private set; }
    public int InactiveCount { get; private set; }
    public int TerminatedCount { get; private set; }
    public int PendingReviewCount { get; private set; }
    public int MaxDepartmentCount => Departments.Count == 0 ? 0 : Departments.Max(x => x.Count);
    public int MaxHireCount => HiringTrend.Count == 0 ? 0 : HiringTrend.Max(x => x.Count);
    public IReadOnlyList<DepartmentMetric> Departments { get; private set; } = [];
    public IReadOnlyList<MonthMetric> HiringTrend { get; private set; } = [];

    public sealed record DepartmentMetric(string Name, int Count);
    public sealed record MonthMetric(string Label, int Count);

    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        return new JsonResult(new {
            page = "personnel",
            totalCount = TotalCount,
            activeCount = ActiveCount,
            onLeaveCount = OnLeaveCount,
            suspendedCount = SuspendedCount,
            inactiveCount = InactiveCount,
            terminatedCount = TerminatedCount,
            pendingReviewCount = PendingReviewCount,
            departments = Departments,
            hiringTrend = HiringTrend,
            refreshedAt = DateTime.UtcNow.ToString("o")
        });
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (db.CurrentCompanyId is not int companyId) return Forbid();

        if (!User.IsInRole("SuperAdmin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Forbid();
            var allowed = await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == companyId && x.UserId == userId && x.IsActive &&
                (x.Role == "CompanyAdmin" || x.Role == "HRManager"), cancellationToken);
            if (!allowed) return Forbid();
        }

        CompanyName = await db.Companies.AsNoTracking()
            .Where(x => x.Id == companyId && x.IsActive)
            .Select(x => x.Name).FirstOrDefaultAsync(cancellationToken) ?? "";

        var people = db.Personnel.AsNoTracking().Where(x => x.CompanyId == companyId);
        TotalCount = await people.CountAsync(cancellationToken);
        ActiveCount = await people.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active, cancellationToken);
        OnLeaveCount = await people.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.OnLeave, cancellationToken);
        SuspendedCount = await people.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Suspended, cancellationToken);
        InactiveCount = await people.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Inactive, cancellationToken);
        TerminatedCount = await people.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated, cancellationToken);
        PendingReviewCount = await people.CountAsync(x => !x.EmploymentStatusConfirmed, cancellationToken);

        var departmentRows = await people
            .GroupBy(x => x.Department)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g => new DepartmentMetric(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
        Departments = departmentRows
            .Select(x => x with { Name = string.IsNullOrWhiteSpace(x.Name) ? "بدون واحد سازمانی" : x.Name })
            .ToArray();

        var tehranNow = PersianFiscalCalendar.TehranNow(DateTime.UtcNow);
        var today = DateOnly.FromDateTime(tehranNow);
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-11);
        var hireDates = await people
            .Where(x => x.HireDate.HasValue && x.HireDate.Value >= firstMonth && x.HireDate.Value <= today)
            .Select(x => x.HireDate)
            .ToListAsync(cancellationToken);

        var persianCalendar = new PersianCalendar();
        var trend = new List<MonthMetric>(12);
        for (var index = 0; index < 12; index++)
        {
            var month = firstMonth.AddMonths(index);
            var monthDate = month.ToDateTime(TimeOnly.MinValue);
            var persianMonth = persianCalendar.GetMonth(monthDate);
            var persianYear = persianCalendar.GetYear(monthDate);
            var count = hireDates.Count(x => x.HasValue && x.Value.Year == month.Year && x.Value.Month == month.Month);
            trend.Add(new MonthMetric($"{PersianMonths[persianMonth - 1]} {persianYear.ToString("0000", CultureInfo.GetCultureInfo("fa-IR"))}", count));
        }
        HiringTrend = trend;
        return Page();
    }
}
