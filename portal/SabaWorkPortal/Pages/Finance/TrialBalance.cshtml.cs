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
    public sealed record FinanceDetailTrialBalanceRow(int DetailAccountId, string Code, string Name, decimal OpeningDebit, decimal OpeningCredit, decimal PeriodDebit, decimal PeriodCredit, decimal DebitBalance, decimal CreditBalance);
    public IReadOnlyList<FinanceDetailTrialBalanceRow> DetailRows { get; private set; } = [];
    public decimal TotalOpeningDebit { get; private set; }
    public decimal TotalOpeningCredit { get; private set; }
    public decimal TotalPeriodDebit { get; private set; }
    public decimal TotalPeriodCredit { get; private set; }
    public decimal TotalDebitBalance { get; private set; }
    public decimal TotalCreditBalance { get; private set; }

    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        return new JsonResult(new {
            fromDate = FromDate.ToString("yyyy-MM-dd"),
            toDate = ToDate.ToString("yyyy-MM-dd"),
            totalOpeningDebit = TotalOpeningDebit,
            totalOpeningCredit = TotalOpeningCredit,
            totalPeriodDebit = TotalPeriodDebit,
            totalPeriodCredit = TotalPeriodCredit,
            totalDebitBalance = TotalDebitBalance,
            totalCreditBalance = TotalCreditBalance,
            rows = Rows.OrderByDescending(x => Math.Max(x.DebitBalance, x.CreditBalance)).Take(10)
                .Select(x => new { x.AccountId, x.Code, x.Name, x.DebitBalance, x.CreditBalance })
        });
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع گزارش نباید پس از تاریخ پایان باشد.");
            return Page();
        }

        var usedAccountIds = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId
                && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate <= ToDate
            select line.AccountId)
            .Distinct().ToArrayAsync(cancellationToken);

        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting
                && (x.IsActive || usedAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);

        // Use the same audited-ledger basis as the executive dashboard and
        // financial statements: ignore technical closing vouchers (712/713)
        // and repeated annual opening vouchers (711).
        var openingJournalRows =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId
                && journal.CompanyId == companyId
                && account.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && account.AccountType == FinanceAccountType.Memorandum
                && account.Code == "711"
            select new { JournalId = journal.Id, journal.JournalDate };

        var firstOpeningDate = await openingJournalRows
            .Select(x => x.JournalDate)
            .OrderBy(x => x)
            .FirstOrDefaultAsync(cancellationToken);

        var subsequentOpeningJournalIds = openingJournalRows
            .Where(x => x.JournalDate > firstOpeningDate)
            .Select(x => x.JournalId)
            .Distinct();

        var openingJournalIds = openingJournalRows
            .Select(x => x.JournalId)
            .Distinct();

        var closingJournalIds =
            (from line in db.FinanceJournalLines.AsNoTracking()
             join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
             where line.CompanyId == companyId
                && account.CompanyId == companyId
                && account.AccountType == FinanceAccountType.Memorandum
                && (account.Code == "712" || account.Code == "713")
             select line.JournalId).Distinct();

        var movementTotals =
            await (from line in db.FinanceJournalLines.AsNoTracking()
                   join journal in db.FinanceJournals.AsNoTracking()
                       on new { line.CompanyId, line.JournalId }
                       equals new { journal.CompanyId, JournalId = journal.Id }
                   where line.CompanyId == companyId
                       && journal.CompanyId == companyId
                       && journal.Status == FinanceJournalStatus.Posted
                       && journal.JournalDate <= ToDate
                       && usedAccountIds.Contains(line.AccountId)
                       && !closingJournalIds.Contains(journal.Id)
                       && !subsequentOpeningJournalIds.Contains(journal.Id)
                       && (!openingJournalIds.Contains(journal.Id) || journal.JournalDate < FromDate)
                   group line by new { line.AccountId, IsOpening = journal.JournalDate < FromDate } into grouped
                   select new
                   {
                       grouped.Key.AccountId,
                       grouped.Key.IsOpening,
                       Debit = grouped.Sum(x => x.Debit),
                       Credit = grouped.Sum(x => x.Credit)
                   }).ToListAsync(cancellationToken);

        // Annual opening entries are brought forward only once and never
        // counted as period activity; period movement starts after the opening.
        var openingMovementTotals = movementTotals.Where(x => x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var periodMovementTotals = movementTotals.Where(x => !x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();

        // The calculator receives opening balances and period movements separately.
        var openingMovements = openingMovementTotals;
        var periodMovements = periodMovementTotals;
        Rows = FinanceTrialBalanceCalculator.Calculate(accounts, openingMovements, periodMovements)
            .Where(x => x.OpeningDebitBalance != 0m || x.OpeningCreditBalance != 0m
                || x.PeriodDebit != 0m || x.PeriodCredit != 0m
                || x.DebitBalance != 0m || x.CreditBalance != 0m)
            .ToArray();

        var detailMovementTotals = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && line.DetailAccountId != null
                && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate <= ToDate
                && usedAccountIds.Contains(line.AccountId)
                && !closingJournalIds.Contains(journal.Id)
                && !subsequentOpeningJournalIds.Contains(journal.Id)
                && (!openingJournalIds.Contains(journal.Id) || journal.JournalDate < FromDate)
            group line by new { DetailAccountId = line.DetailAccountId!.Value, IsOpening = journal.JournalDate < FromDate } into grouped
            select new
            {
                grouped.Key.DetailAccountId,
                grouped.Key.IsOpening,
                Debit = grouped.Sum(x => x.Debit),
                Credit = grouped.Sum(x => x.Credit)
            }).ToListAsync(cancellationToken);

        var detailIds = detailMovementTotals.Select(x => x.DetailAccountId).Distinct().ToArray();
        var detailAccounts = await db.FinanceDetailAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && detailIds.Contains(x.Id))
            .OrderBy(x => x.Code).ToListAsync(cancellationToken);
        var detailTotals = detailMovementTotals.GroupBy(x => x.DetailAccountId)
            .ToDictionary(g => g.Key, g => new
            {
                OpeningDebit = g.Where(x => x.IsOpening).Sum(x => x.Debit),
                OpeningCredit = g.Where(x => x.IsOpening).Sum(x => x.Credit),
                PeriodDebit = g.Where(x => !x.IsOpening).Sum(x => x.Debit),
                PeriodCredit = g.Where(x => !x.IsOpening).Sum(x => x.Credit)
            });
        DetailRows = detailAccounts.Select(detail =>
        {
            var total = detailTotals[detail.Id];
            var openingNet = total.OpeningDebit - total.OpeningCredit;
            var closingNet = openingNet + total.PeriodDebit - total.PeriodCredit;
            return new FinanceDetailTrialBalanceRow(detail.Id, detail.Code, detail.Name,
                Math.Max(0m, openingNet), Math.Max(0m, -openingNet),
                total.PeriodDebit, total.PeriodCredit,
                Math.Max(0m, closingNet), Math.Max(0m, -closingNet));
        }).ToArray();
        TotalOpeningDebit = Rows.Sum(x => x.OpeningDebitBalance);
        TotalOpeningCredit = Rows.Sum(x => x.OpeningCreditBalance);
        TotalPeriodDebit = Rows.Sum(x => x.PeriodDebit);
        TotalPeriodCredit = Rows.Sum(x => x.PeriodCredit);
        TotalDebitBalance = Rows.Sum(x => x.DebitBalance);
        TotalCreditBalance = Rows.Sum(x => x.CreditBalance);

        return Page();
    }
}
