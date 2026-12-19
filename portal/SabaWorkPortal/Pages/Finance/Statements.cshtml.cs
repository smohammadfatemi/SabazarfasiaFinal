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

        var result = await AuditedReportLedgerSnapshotService.GetStatementResultAsync(
            db, companyId, FromDate, ToDate, ct);
        if (result is null) return Page();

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
