using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class StatementsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateOnly FromDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).Start;

    [BindProperty(SupportsGet = true)]
    public DateOnly ToDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);

    public IReadOnlyList<FinanceStatementAccountRow> BalanceSheetRows { get; private set; } = [];
    public IReadOnlyList<FinanceStatementAccountRow> IncomeRows { get; private set; } = [];
    public decimal TotalAssets { get; private set; }
    public decimal TotalLiabilities { get; private set; }
    public decimal TotalEquity { get; private set; }
    public decimal TotalRevenue { get; private set; }
    public decimal TotalExpenses { get; private set; }
    public decimal TotalCostOfSales { get; private set; }
    public decimal NetProfit { get; private set; }
    public decimal CumulativeNetIncome { get; private set; }
    public decimal BalanceSheetDifference { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع گزارش نباید پس از تاریخ پایان باشد.");
            return Page();
        }

        var postedLines =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId
                && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate <= ToDate
            select new { line.AccountId, journal.JournalDate, line.Debit, line.Credit };

        var usedAccountIds = await postedLines.Select(x => x.AccountId).Distinct().ToArrayAsync(ct);
        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting &&
                (x.IsActive || usedAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code)
            .ToListAsync(ct);

        var cumulativeData = await postedLines
            .GroupBy(x => x.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);

        var periodData = await postedLines
            .Where(x => x.JournalDate >= FromDate && x.JournalDate <= ToDate)
            .GroupBy(x => x.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);

        var result = FinanceStatementCalculator.Calculate(
            accounts,
            cumulativeData.Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)),
            periodData.Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)));

        BalanceSheetRows = result.BalanceSheetRows;
        IncomeRows = result.IncomeRows;
        TotalAssets = result.TotalAssets;
        TotalLiabilities = result.TotalLiabilities;
        TotalEquity = result.TotalEquity;
        TotalRevenue = result.TotalRevenue;
        TotalExpenses = result.TotalExpenses;
        TotalCostOfSales = result.TotalCostOfSales;
        NetProfit = result.NetProfit;
        CumulativeNetIncome = result.CumulativeNetIncome;
        BalanceSheetDifference = result.BalanceSheetDifference;
        return Page();
    }
}
