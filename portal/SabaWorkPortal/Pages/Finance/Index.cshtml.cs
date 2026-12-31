using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class IndexModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public int OpenFiscalPeriods { get; private set; }
    public int DraftJournals { get; private set; }
    public int AwaitingApproval { get; private set; }
    public int PostedJournalsThisPeriod { get; private set; }
    public decimal PostedDebitsThisPeriod { get; private set; }
    public decimal PostedCreditsThisPeriod { get; private set; }
    public IReadOnlyList<FinanceJournal> RecentJournals { get; private set; } = [];
    public sealed record MonthlyJournalPoint(int Month, string Name, int Count);
    public IReadOnlyList<MonthlyJournalPoint> MonthlyJournalCounts { get; private set; } = [];
    public int MonthlyJournalMaximum { get; private set; }

    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var today = PersianFiscalCalendar.Today(DateTime.UtcNow);
        var activePeriod = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open
                && x.StartDate <= today && x.EndDate >= today)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new { x.Id })
            .FirstOrDefaultAsync(cancellationToken);

        if (activePeriod is not null)
        {
            var posted = db.FinanceJournals.AsNoTracking().Where(
                x => x.CompanyId == companyId && x.FiscalPeriodId == activePeriod.Id
                    && x.Status == FinanceJournalStatus.Posted);

            var totals = await posted.GroupBy(_ => 1)
                .Select(group => new
                {
                    Count = group.Count(),
                    Debits = group.Sum(x => x.TotalDebit),
                    Credits = group.Sum(x => x.TotalCredit)
                })
                .SingleOrDefaultAsync(cancellationToken);

            PostedJournalsThisPeriod = totals?.Count ?? 0;
            var journalDates = await posted.Select(x => x.JournalDate).ToListAsync(cancellationToken);
            var persianCalendar = new System.Globalization.PersianCalendar();
            var counts = journalDates.GroupBy(date => persianCalendar.GetMonth(
                    date.ToDateTime(TimeOnly.MinValue)))
                .ToDictionary(group => group.Key, group => group.Count());

            var persianCulture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo
                .GetCultureInfo("fa-IR").Clone();
            persianCulture.DateTimeFormat.Calendar = persianCalendar;
            var monthNames = Enumerable.Range(1, 12)
                .Select(persianCulture.DateTimeFormat.GetMonthName)
                .ToArray();

            var throughMonth = Math.Clamp(today.Month, 1, 12);
            MonthlyJournalCounts = Enumerable.Range(1, throughMonth)
                .Select(month => new MonthlyJournalPoint(month, monthNames[month - 1],
                    counts.GetValueOrDefault(month)))
                .ToArray();
            MonthlyJournalMaximum = MonthlyJournalCounts.Count == 0
                ? 0 : MonthlyJournalCounts.Max(x => x.Count);
        }

        return new JsonResult(new
        {
            page = "finance-journals",
            postedJournalsThisPeriod = PostedJournalsThisPeriod,
            monthlyJournalCounts = MonthlyJournalCounts,
            monthlyJournalMaximum = MonthlyJournalMaximum,
            refreshedAt = DateTime.UtcNow.ToString("o")
        });
    }
    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var today = PersianFiscalCalendar.Today(DateTime.UtcNow);
        var activePeriod = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open
                && x.StartDate <= today && x.EndDate >= today)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

        OpenFiscalPeriods = await db.FinanceFiscalPeriods.CountAsync(
            x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open, cancellationToken);

        DraftJournals = await db.FinanceJournals.CountAsync(
            x => x.CompanyId == companyId && x.Status == FinanceJournalStatus.Draft, cancellationToken);

        AwaitingApproval = await db.FinanceJournals.CountAsync(
            x => x.CompanyId == companyId && x.Status == FinanceJournalStatus.Submitted, cancellationToken);

        if (activePeriod is not null)
        {
            var posted = db.FinanceJournals.AsNoTracking().Where(
                x => x.CompanyId == companyId && x.FiscalPeriodId == activePeriod.Id
                    && x.Status == FinanceJournalStatus.Posted);
            PostedJournalsThisPeriod = await posted.CountAsync(cancellationToken);
            PostedDebitsThisPeriod = await posted.SumAsync(x => (decimal?)x.TotalDebit, cancellationToken) ?? 0m;
            PostedCreditsThisPeriod = await posted.SumAsync(x => (decimal?)x.TotalCredit, cancellationToken) ?? 0m;
            var journalDates = await posted.Select(x => x.JournalDate).ToListAsync(cancellationToken);
            var persianCalendar = new System.Globalization.PersianCalendar();
            var counts = journalDates.GroupBy(date => persianCalendar.GetMonth(
                    date.ToDateTime(TimeOnly.MinValue)))
                .ToDictionary(group => group.Key, group => group.Count());
            var monthNames = new[] { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
            // Show only elapsed months in the active Persian fiscal year; never plot future months as zero.
            var throughMonth = Math.Clamp(today.Month, 1, 12);
            MonthlyJournalCounts = Enumerable.Range(1, throughMonth)
                .Select(month => new MonthlyJournalPoint(month, monthNames[month - 1],
                    counts.GetValueOrDefault(month)))
                .ToArray();
            MonthlyJournalMaximum = MonthlyJournalCounts.Max(x => x.Count);
        }

        RecentJournals = await db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(12)
            .ToListAsync(cancellationToken);

        return Page();
    }
}
