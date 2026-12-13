using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class TrialBalanceModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateOnly FromDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).Start;

    [BindProperty(SupportsGet = true)]
    public DateOnly ToDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);

    public IReadOnlyList<FinanceTrialBalanceRow> Rows { get; private set; } = [];
    public decimal TotalPeriodDebit { get; private set; }
    public decimal TotalPeriodCredit { get; private set; }
    public decimal TotalDebitBalance { get; private set; }
    public decimal TotalCreditBalance { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع گزارش نباید بعد از تاریخ پایان باشد.");
            return Page();
        }

        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);

        var movements = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId
                && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= FromDate
                && journal.JournalDate <= ToDate
            select new FinanceTrialBalanceMovement(line.AccountId, line.Debit, line.Credit))
            .ToListAsync(cancellationToken);

        Rows = FinanceTrialBalanceCalculator.Calculate(accounts, movements);
        TotalPeriodDebit = Rows.Sum(x => x.PeriodDebit);
        TotalPeriodCredit = Rows.Sum(x => x.PeriodCredit);
        TotalDebitBalance = Rows.Sum(x => x.DebitBalance);
        TotalCreditBalance = Rows.Sum(x => x.CreditBalance);
        return Page();
    }
}