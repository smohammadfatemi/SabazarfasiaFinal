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

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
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
        }

        RecentJournals = await db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(12)
            .ToListAsync(cancellationToken);

        return Page();
    }
}
