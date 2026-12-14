using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class RatiosModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateOnly FromDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).Start;
    [BindProperty(SupportsGet = true)]
    public DateOnly ToDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);
    [BindProperty] public int AccountId { get; set; }
    [BindProperty] public FinanceAnalysisRole Role { get; set; }
    [BindProperty] public DateOnly EffectiveFrom { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);

    public IReadOnlyList<FinanceRatioResult> Ratios { get; private set; } = [];
    public IReadOnlyList<FinanceAccount> Accounts { get; private set; } = [];
    public IReadOnlyList<FinanceAccountAnalysisMapping> Mappings { get; private set; } = [];
    public IReadOnlyList<(int Id, string Name)> Roles { get; } =
        Enum.GetValues<FinanceAnalysisRole>().Where(IsAssignableRole)
            .Select(x => ((int)x, RoleName(x))).ToArray();
    public int UnmappedPostingAccounts { get; private set; }
    public bool HasPostedData { get; private set; }
    public decimal BalanceDifference { get; private set; }
    public int ReclassifiedBalanceAccounts { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع باید قبل از تاریخ پایان باشد.");
            return Page();
        }

        var usedAccountIds = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted && journal.JournalDate <= ToDate
            select line.AccountId)
            .Distinct().ToArrayAsync(ct);

        Accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting &&
                (x.IsActive || usedAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        Mappings = await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EffectiveFrom <= ToDate &&
                (x.EffectiveTo == null || x.EffectiveTo >= FromDate))
            .OrderBy(x => x.AccountId).ThenByDescending(x => x.EffectiveFrom).ToListAsync(ct);

        var activeMappings = Mappings.Where(x => x.EffectiveFrom <= ToDate &&
            (x.EffectiveTo == null || x.EffectiveTo >= FromDate))
            .GroupBy(x => new { x.AccountId, x.Role }).ToDictionary(x => x.Key, x => x.OrderByDescending(m => m.EffectiveFrom).First());
        UnmappedPostingAccounts = usedAccountIds.Count(id => !activeMappings.Keys.Any(key => key.AccountId == id));

        var accountIds = Accounts.Select(x => x.Id).ToArray();
        var posted = from line in db.FinanceJournalLines.AsNoTracking()
                     join journal in db.FinanceJournals.AsNoTracking()
                       on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
                     where line.CompanyId == companyId && journal.CompanyId == companyId
                       && journal.Status == FinanceJournalStatus.Posted
                       && accountIds.Contains(line.AccountId) && journal.JournalDate <= ToDate
                     select new { line.AccountId, journal.JournalDate, line.Debit, line.Credit };
        var movements = await posted.GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < FromDate })
            .Select(g => new { g.Key.AccountId, IsOpening = g.Key.IsOpening, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);
        var periodMovements = await posted.Where(x => x.JournalDate >= FromDate)
            .GroupBy(x => x.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);
        HasPostedData = movements.Count > 0 || periodMovements.Count > 0;

        var accountById = Accounts.ToDictionary(x => x.Id);
        var openingByAccount = movements.Where(x => x.IsOpening)
            .ToDictionary(x => x.AccountId, x => (x.Debit, x.Credit));
        var inPeriodByAccount = movements.Where(x => !x.IsOpening)
            .ToDictionary(x => x.AccountId, x => (x.Debit, x.Credit));

        decimal AccountBalance(int accountId, bool closing)
        {
            var opening = openingByAccount.GetValueOrDefault(accountId);
            var inPeriod = inPeriodByAccount.GetValueOrDefault(accountId);
            return Signed(accountById[accountId],
                opening.Debit + (closing ? inPeriod.Debit : 0m),
                opening.Credit + (closing ? inPeriod.Credit : 0m));
        }
        int[] MappedAccountIds(FinanceAnalysisRole role) => activeMappings.Values
            .Where(m => m.Role == role).Select(m => m.AccountId).Distinct().ToArray();
        decimal PositiveBalance(FinanceAnalysisRole role, bool closing) =>
            MappedAccountIds(role).Sum(id => Math.Max(0m, AccountBalance(id, closing)));
        decimal NegativeBalance(FinanceAnalysisRole role, bool closing) =>
            MappedAccountIds(role).Sum(id => Math.Max(0m, -AccountBalance(id, closing)));
        decimal Period(FinanceAnalysisRole role)
        {
            var ids = MappedAccountIds(role).ToHashSet();
            return periodMovements.Where(m => ids.Contains(m.AccountId))
                .Sum(m => Signed(accountById[m.AccountId], m.Debit, m.Credit));
        }
        decimal End(FinanceAnalysisRole role) => PositiveBalance(role, true);
        decimal Average(FinanceAnalysisRole role) =>
            (PositiveBalance(role, false) + PositiveBalance(role, true)) / 2m;

        var openingMovements = movements.Where(x => x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var periodData = periodMovements
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var cumulativeData = openingMovements.Concat(periodData).ToArray();
        var closingStatements = FinanceStatementCalculator.Calculate(Accounts, cumulativeData, periodData);
        var openingStatements = FinanceStatementCalculator.Calculate(Accounts, openingMovements, []);
        var totalAssets = closingStatements.TotalAssets;
        var totalLiabilities = closingStatements.TotalLiabilities;
        var totalEquity = closingStatements.TotalEquity;
        ReclassifiedBalanceAccounts = Accounts.Count(account =>
            (account.AccountType is FinanceAccountType.Asset or FinanceAccountType.Liability) &&
            AccountBalance(account.Id, true) < 0m);
        var netSales = Period(FinanceAnalysisRole.NetSales);
        var cogs = Period(FinanceAnalysisRole.CostOfGoodsSold);
        var grossProfit = netSales - cogs;
        var operatingProfit = grossProfit - Period(FinanceAnalysisRole.OperatingExpenses);
        var netProfit = closingStatements.NetProfit;
        var interest = Period(FinanceAnalysisRole.InterestExpense);

        Ratios = FinanceRatioCalculator.Calculate(new FinanceRatioInputs(
            CurrentAssets: End(FinanceAnalysisRole.CurrentAsset) + NegativeBalance(FinanceAnalysisRole.CurrentLiability, true),
            Inventory: End(FinanceAnalysisRole.Inventory),
            CashAndCashEquivalents: End(FinanceAnalysisRole.CashEquivalent),
            CurrentLiabilities: End(FinanceAnalysisRole.CurrentLiability) + NegativeBalance(FinanceAnalysisRole.CurrentAsset, true),
            TotalAssets: totalAssets, TotalLiabilities: totalLiabilities, TotalEquity: totalEquity,
            NetSales: netSales, CostOfGoodsSold: cogs, GrossProfit: grossProfit,
            OperatingProfit: operatingProfit, NetProfit: netProfit, InterestExpense: interest,
            AverageInventory: Average(FinanceAnalysisRole.Inventory),
            AverageReceivables: Average(FinanceAnalysisRole.Receivables),
            NetCreditSales: Period(FinanceAnalysisRole.CreditSales),
            AverageFixedAssets: Average(FinanceAnalysisRole.FixedAssets),
            AverageTotalAssets: (openingStatements.TotalAssets + totalAssets) / 2m,
            AverageEquity: (openingStatements.TotalEquity + totalEquity) / 2m,
            AveragePayables: Average(FinanceAnalysisRole.Payables),
            NetCreditPurchases: Period(FinanceAnalysisRole.CreditPurchases),
            PeriodDays: ToDate.DayNumber - FromDate.DayNumber + 1,
            MarketCapitalization: null, EarningsAttributableToOwners: null,
            SalesForMarketMultiple: null, DividendsDeclared: null, NetIncomeForDividend: null));

        BalanceDifference = closingStatements.BalanceSheetDifference;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveMappingAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (!Enum.IsDefined(Role) || !IsAssignableRole(Role) || EffectiveFrom == default) return BadRequest();
        var account = await db.FinanceAccounts.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == AccountId && x.IsPosting, ct);
        if (account is null) return NotFound();

        var existing = await db.FinanceAccountAnalysisMappings
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.AccountId == AccountId &&
                x.Role == Role && x.EffectiveFrom == EffectiveFrom, ct);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var oldValue = existing is null ? null : $"{existing.Role}";
        if (existing is null)
        {
            existing = new FinanceAccountAnalysisMapping
            {
                CompanyId = companyId, AccountId = AccountId, EffectiveFrom = EffectiveFrom,
                Role = Role, CreatedByUserId = userId
            };
            db.FinanceAccountAnalysisMappings.Add(existing);
        }
        else
        {
            existing.Role = Role;
            existing.UpdatedByUserId = userId;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = "FinanceAccountAnalysisMapping",
            EntityId = $"{AccountId}:{(int)Role}:{EffectiveFrom:yyyyMMdd}", ActionKey = existing.Id == 0 ? "Create" : "Update",
            PreviousValue = oldValue, NewValue = Role.ToString(), UserId = userId
        });
        await db.SaveChangesAsync(ct);
        TempData["SuccessMessage"] = "طبقه‌بندی تحلیلی حساب ذخیره شد.";
        return RedirectToPage(new { FromDate, ToDate });
    }

    private static decimal Signed(FinanceAccount account, decimal debit, decimal credit)
        => account.Nature == FinanceAccountNature.Debit ? debit - credit : credit - debit;

    public static string RoleName(FinanceAnalysisRole role) => role switch
    {
        FinanceAnalysisRole.CurrentAsset => "دارایی جاری",
        FinanceAnalysisRole.Inventory => "موجودی کالا",
        FinanceAnalysisRole.CashEquivalent => "وجه نقد و معادل نقد",
        FinanceAnalysisRole.CurrentLiability => "بدهی جاری",
        FinanceAnalysisRole.TotalAsset => "کل دارایی‌ها",
        FinanceAnalysisRole.TotalLiability => "کل بدهی‌ها",
        FinanceAnalysisRole.Equity => "حقوق مالکانه",
        FinanceAnalysisRole.NetSales => "فروش خالص",
        FinanceAnalysisRole.CostOfGoodsSold => "بهای تمام‌شده فروش",
        FinanceAnalysisRole.GrossProfit => "سود ناخالص",
        FinanceAnalysisRole.OperatingProfit => "سود عملیاتی",
        FinanceAnalysisRole.NetProfit => "سود خالص",
        FinanceAnalysisRole.InterestExpense => "هزینه بهره",
        FinanceAnalysisRole.Receivables => "مطالبات تجاری",
        FinanceAnalysisRole.FixedAssets => "دارایی ثابت",
        FinanceAnalysisRole.Payables => "پرداختنی تجاری",
        FinanceAnalysisRole.CreditSales => "فروش اعتباری خالص",
        FinanceAnalysisRole.CreditPurchases => "خرید اعتباری خالص",
        FinanceAnalysisRole.MarketCapitalization => "ارزش بازار",
        FinanceAnalysisRole.EarningsAttributableToOwners => "سود منتسب به مالکان",
        FinanceAnalysisRole.DividendsDeclared => "سود تقسیمی",
        FinanceAnalysisRole.OperatingExpenses => "هزینه‌های عملیاتی",
        _ => role.ToString()
    };

    private static bool IsAssignableRole(FinanceAnalysisRole role) => role is
        FinanceAnalysisRole.CurrentAsset or FinanceAnalysisRole.Inventory or
        FinanceAnalysisRole.CashEquivalent or FinanceAnalysisRole.CurrentLiability or
        FinanceAnalysisRole.NetSales or FinanceAnalysisRole.CostOfGoodsSold or
        FinanceAnalysisRole.InterestExpense or FinanceAnalysisRole.Receivables or
        FinanceAnalysisRole.FixedAssets or FinanceAnalysisRole.Payables or
        FinanceAnalysisRole.CreditSales or FinanceAnalysisRole.CreditPurchases or
        FinanceAnalysisRole.OperatingExpenses;
}
