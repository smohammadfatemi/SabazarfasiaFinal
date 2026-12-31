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
    public sealed record FiscalPeriodOption(int Id, string Code, string Name, DateOnly StartDate, DateOnly EndDate)
    {
        public string Label => string.IsNullOrWhiteSpace(Name) ? Code : $"{Name} ({Code})";
    }

    public sealed record RatioCategoryOption(string Key, string Label, IReadOnlyList<string> Categories, int Count);

    [BindProperty(SupportsGet = true)] public int? FiscalPeriodId { get; set; }
    [BindProperty(SupportsGet = true)] public string Category { get; set; } = "overview";
    [BindProperty(SupportsGet = true)] public bool ShowUnavailable { get; set; }
    [BindProperty(SupportsGet = true)] public int? ReportYear { get; set; }
    [BindProperty(SupportsGet = true)] public int? ReportQuarter { get; set; }
    public bool IsQuarterlyReport { get; private set; }
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public FiscalPeriodOption? SelectedPeriod { get; private set; }
    public int? MappingFiscalPeriodId => FiscalPeriods.FirstOrDefault(p => p.StartDate <= FromDate && p.EndDate >= ToDate)?.Id ?? SelectedPeriod?.Id ?? FiscalPeriodId;
    public string? PreviousPeriodLabel { get; private set; }
    public IReadOnlyList<FiscalPeriodOption> FiscalPeriods { get; private set; } = [];
    public IReadOnlyList<FinanceRatioResult> Ratios { get; private set; } = [];
    public IReadOnlyList<FinanceAccount> Accounts { get; private set; } = [];
    public IReadOnlyList<FinanceAccountAnalysisMapping> Mappings { get; private set; } = [];
    public IReadOnlyList<RatioCategoryOption> CategoryOptions { get; private set; } = [];
    public IReadOnlyList<FinanceRatioResult> SummaryRatios => Ratios
        .Where(x => new[] { "CURRENT", "QUICK", "CASH", "DEBT_ASSETS", "NET_MARGIN", "ROA", "ROE" }.Contains(x.Code))
        .ToArray();
    public IReadOnlyList<FinanceRatioResult> VisibleRatios
    {
        get
        {
            if (Category == "overview") return [];
            var option = CategoryOptions.FirstOrDefault(x => x.Key == Category);
            if (option is null) return [];
            var query = Ratios.Where(x => option.Categories.Contains(x.Category));
            return (ShowUnavailable ? query : query.Where(x => x.IsAvailable)).ToArray();
        }
    }
    public string SelectedCategoryLabel => CategoryOptions.FirstOrDefault(x => x.Key == Category)?.Label ?? "خلاصه مدیریتی";
    public int AvailableRatioCount => Ratios.Count(x => x.IsAvailable);
    public int UnavailableRatioCount => Ratios.Count - AvailableRatioCount;
    public int UnmappedPostingAccounts { get; private set; }
    public bool HasPostedData { get; private set; }
    public decimal BalanceDifference { get; private set; }
    public decimal ReportTotalAssets { get; private set; }
    public decimal ReportTotalLiabilities { get; private set; }
    public decimal ReportTotalEquity { get; private set; }
    public decimal ReportCurrentAssets { get; private set; }
    public decimal ReportCurrentLiabilities { get; private set; }
    public decimal ReportNetSales { get; private set; }
    public decimal ReportCostOfGoodsSold { get; private set; }
    public decimal ReportGrossProfit { get; private set; }
    public decimal ReportOperatingProfit { get; private set; }
    public decimal ReportNetProfit { get; private set; }
    public int ReclassifiedBalanceAccounts { get; private set; }
    public ManufacturingKpiResult? ManufacturingKpis { get; private set; }
    public IReadOnlyList<ManufacturingCostKpiRow> ManufacturingCosts { get; private set; } = [];
    public CashFlowStatementResult? CashFlowStatement { get; private set; }
    public decimal? OpeningCashBalance { get; private set; }
    public decimal? ClosingCashBalance { get; private set; }
    public decimal? CashFlowReconciliationDifference { get; private set; }
    public sealed record ManufacturingCostKpiRow(string CurrencyCode, decimal MaterialCost, decimal ConversionCost, decimal TotalCost, decimal? CostPerGoodUnit);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        // Default the optional quarterly comparison to the current Persian year, not a stale hard-coded year.
        ReportYear ??= PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).PersianYear;

        FiscalPeriods = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(p => p.CompanyId == companyId && db.FinanceJournals.Any(j =>
                j.CompanyId == companyId && j.FiscalPeriodId == p.Id && j.Status == FinanceJournalStatus.Posted))
            .OrderByDescending(p => p.StartDate)
            .Select(p => new FiscalPeriodOption(p.Id, p.Code, p.Name, p.StartDate, p.EndDate))
            .ToListAsync(ct);
        SelectedPeriod = FiscalPeriods.FirstOrDefault(p => p.Id == FiscalPeriodId) ?? FiscalPeriods.FirstOrDefault();
        if (SelectedPeriod is not null)
        {
            FiscalPeriodId = SelectedPeriod.Id;
            FromDate = SelectedPeriod.StartDate;
            ToDate = SelectedPeriod.EndDate;
        }
        else
        {
            var current = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow);
            FromDate = current.Start;
            ToDate = PersianFiscalCalendar.Today(DateTime.UtcNow);
        }
        if (ReportYear is >= 1300 and <= 1500 && ReportQuarter is >= 1 and <= 4)
        {
            var calendar = new System.Globalization.PersianCalendar();
            var firstMonth = (ReportQuarter.Value - 1) * 3 + 1;
            var lastMonth = firstMonth + 2;
            FromDate = DateOnly.FromDateTime(calendar.ToDateTime(ReportYear.Value, firstMonth, 1, 0, 0, 0, 0));
            ToDate = DateOnly.FromDateTime(calendar.ToDateTime(ReportYear.Value, lastMonth,
                calendar.GetDaysInMonth(ReportYear.Value, lastMonth), 0, 0, 0, 0));
            IsQuarterlyReport = true;
        }
        if (Category != "overview" && Category != "all" &&
            !new[] { "liquidity", "activity", "solvency", "profitability", "dupont", "cashflow", "growth", "advanced", "market", "policy" }.Contains(Category))
            Category = "overview";

        // Posting accounts are a small master-data set. Load them once and derive used IDs
        // from the already grouped ledger movements below, avoiding a separate DISTINCT scan
        // across the entire journal-line history on every ratios-page request.
        Accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting)
            .OrderBy(x => x.Code).ToListAsync(ct);
        Mappings = await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EffectiveFrom <= ToDate &&
                (x.EffectiveTo == null || x.EffectiveTo >= FromDate))
            .OrderBy(x => x.AccountId).ThenByDescending(x => x.EffectiveFrom).ToListAsync(ct);

        var activeMappings = Mappings.Where(x => x.EffectiveFrom <= ToDate &&
            (x.EffectiveTo == null || x.EffectiveTo >= FromDate))
            .GroupBy(x => new { x.AccountId, x.Role }).ToDictionary(x => x.Key, x => x.OrderByDescending(m => m.EffectiveFrom).First());
        // Keep posting-account membership in SQL instead of emitting a 1,900-value IN list.
        var accountIds = db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting)
            .Select(x => x.Id);
        var posted = from line in db.FinanceJournalLines.AsNoTracking()
                     join journal in db.FinanceJournals.AsNoTracking()
                       on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
                     where line.CompanyId == companyId && journal.CompanyId == companyId
                       && journal.Status == FinanceJournalStatus.Posted
                       && accountIds.Any(accountId => accountId == line.AccountId) && journal.JournalDate <= ToDate
                     select new { JournalId = journal.Id, line.AccountId, journal.JournalDate, line.Debit, line.Credit };

        // Tadbir year-end closing vouchers carry the dedicated memorandum account 713.
        // Keep those vouchers in balance-sheet closing balances, but never treat their
        // clearing lines as current-period sales, costs, expenses or cash flows.
        var closingJournalIds =
            (from line in db.FinanceJournalLines.AsNoTracking()
             join account in db.FinanceAccounts.AsNoTracking()
               on new { line.CompanyId, AccountId = line.AccountId } equals new { account.CompanyId, AccountId = account.Id }
             where line.CompanyId == companyId && account.CompanyId == companyId
               && account.AccountType == FinanceAccountType.Memorandum && account.Code == "713"
             select line.JournalId).Distinct();
        var incomePosted = posted.Where(x => !closingJournalIds.Contains(x.JournalId));

        var movements = await posted.GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < FromDate })
            .Select(g => new { g.Key.AccountId, IsOpening = g.Key.IsOpening, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);
        var usedAccountIds = movements.Select(x => x.AccountId).ToHashSet();
        var mappedAccountIds = activeMappings.Keys.Select(key => key.AccountId).ToHashSet();
        UnmappedPostingAccounts = usedAccountIds.Count(id => !mappedAccountIds.Contains(id));
        var periodMovements = await incomePosted.Where(x => x.JournalDate >= FromDate)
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
        var closingPeriodData = movements.Where(x => !x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var incomePeriodData = periodMovements
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var cumulativeData = openingMovements.Concat(closingPeriodData).ToArray();
        var closingStatements = FinanceStatementCalculator.Calculate(Accounts, cumulativeData, closingPeriodData);
        var incomeStatements = FinanceStatementCalculator.Calculate(Accounts, cumulativeData, incomePeriodData);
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
        var netProfit = incomeStatements.NetProfit;
        ReportTotalAssets = totalAssets;
        ReportTotalLiabilities = totalLiabilities;
        ReportTotalEquity = totalEquity;
        ReportNetSales = netSales;
        ReportCostOfGoodsSold = cogs;
        ReportGrossProfit = grossProfit;
        ReportOperatingProfit = operatingProfit;
        ReportNetProfit = netProfit;
        var interest = Period(FinanceAnalysisRole.InterestExpense);

        bool HasRoleMapping(FinanceAnalysisRole role) => activeMappings.Values.Any(m => m.Role == role);
        var currentAssets = End(FinanceAnalysisRole.CurrentAsset) + NegativeBalance(FinanceAnalysisRole.CurrentLiability, true);
        var currentLiabilities = End(FinanceAnalysisRole.CurrentLiability) + NegativeBalance(FinanceAnalysisRole.CurrentAsset, true);
        ReportCurrentAssets = currentAssets;
        ReportCurrentLiabilities = currentLiabilities;
        var openingCurrentAssets = PositiveBalance(FinanceAnalysisRole.CurrentAsset, false) + NegativeBalance(FinanceAnalysisRole.CurrentLiability, false);
        var openingCurrentLiabilities = PositiveBalance(FinanceAnalysisRole.CurrentLiability, false) + NegativeBalance(FinanceAnalysisRole.CurrentAsset, false);
        decimal? averageWorkingCapital = HasRoleMapping(FinanceAnalysisRole.CurrentAsset) && HasRoleMapping(FinanceAnalysisRole.CurrentLiability)
            ? ((openingCurrentAssets - openingCurrentLiabilities) + (currentAssets - currentLiabilities)) / 2m
            : null;

        var operatingExpenses = Period(FinanceAnalysisRole.OperatingExpenses);
        decimal? retainedEarnings = HasRoleMapping(FinanceAnalysisRole.RetainedEarnings) ? End(FinanceAnalysisRole.RetainedEarnings) : null;
        decimal? depreciation = HasRoleMapping(FinanceAnalysisRole.DepreciationAndAmortization) ? Period(FinanceAnalysisRole.DepreciationAndAmortization) : null;
        decimal? taxExpense = HasRoleMapping(FinanceAnalysisRole.IncomeTaxExpense) ? Period(FinanceAnalysisRole.IncomeTaxExpense) : null;
        decimal? interestBearingDebt = HasRoleMapping(FinanceAnalysisRole.InterestBearingDebt) ? End(FinanceAnalysisRole.InterestBearingDebt) : null;
        decimal? dividendsDeclared = HasRoleMapping(FinanceAnalysisRole.DividendsDeclared) ? Period(FinanceAnalysisRole.DividendsDeclared) : null;
        decimal? earningsAttributable = HasRoleMapping(FinanceAnalysisRole.EarningsAttributableToOwners) ? Period(FinanceAnalysisRole.EarningsAttributableToOwners) : null;
        decimal? profitBeforeTax = taxExpense.HasValue ? netProfit + taxExpense.Value : null;
        decimal? nopat = taxExpense.HasValue && profitBeforeTax is > 0m
            ? operatingProfit * (1m - taxExpense.Value / profitBeforeTax.Value) : null;
        decimal? investedCapital = interestBearingDebt.HasValue
            ? interestBearingDebt.Value + totalEquity - End(FinanceAnalysisRole.CashEquivalent) : null;

        decimal? previousPeriodSales = null;
        decimal? previousPeriodNetProfit = null;
        decimal? previousPeriodTotalAssets = null;
        DateOnly? previousStart = null;
        DateOnly? previousEnd = null;
        var previousPeriod = SelectedPeriod is null ? null :
            FiscalPeriods.Where(p => p.StartDate < SelectedPeriod.StartDate).OrderByDescending(p => p.StartDate).FirstOrDefault();
        if (IsQuarterlyReport && ReportYear.HasValue && ReportQuarter.HasValue)
        {
            var previousYear = ReportYear.Value;
            var previousQuarter = ReportQuarter.Value - 1;
            if (previousQuarter == 0) { previousQuarter = 4; previousYear--; }
            var calendar = new System.Globalization.PersianCalendar();
            var firstMonth = (previousQuarter - 1) * 3 + 1;
            var lastMonth = firstMonth + 2;
            previousStart = DateOnly.FromDateTime(calendar.ToDateTime(previousYear, firstMonth, 1, 0, 0, 0, 0));
            previousEnd = DateOnly.FromDateTime(calendar.ToDateTime(previousYear, lastMonth,
                calendar.GetDaysInMonth(previousYear, lastMonth), 0, 0, 0, 0));
            PreviousPeriodLabel = $"{previousYear} / فصل {previousQuarter}";
        }
        else if (previousPeriod is not null)
        {
            previousStart = previousPeriod.StartDate;
            previousEnd = previousPeriod.EndDate;
            PreviousPeriodLabel = previousPeriod.Label;
        }
        if (previousStart.HasValue && previousEnd.HasValue && (Category is "growth" or "all"))
        {
            var previousClosingMovements = await posted.Where(x => x.JournalDate <= previousEnd.Value)
                .GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < previousStart.Value })
                .Select(g => new { g.Key.AccountId, IsOpening = g.Key.IsOpening, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
                .ToListAsync(ct);
            var previousIncomeMovements = await incomePosted.Where(x => x.JournalDate <= previousEnd.Value)
                .GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < previousStart.Value })
                .Select(g => new { g.Key.AccountId, IsOpening = g.Key.IsOpening, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
                .ToListAsync(ct);
            var previousOpening = previousClosingMovements.Where(x => x.IsOpening)
                .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
            var previousClosingData = previousClosingMovements.Where(x => !x.IsOpening)
                .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
            var previousIncomeData = previousIncomeMovements.Where(x => !x.IsOpening)
                .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
            var previousBalanceSheet = FinanceStatementCalculator.Calculate(Accounts, previousOpening, previousClosingData);
            var previousIncomeStatement = FinanceStatementCalculator.Calculate(Accounts, previousOpening, previousIncomeData);
            previousPeriodNetProfit = previousIncomeStatement.NetProfit;
            previousPeriodTotalAssets = previousBalanceSheet.TotalAssets;
            var netSalesIds = MappedAccountIds(FinanceAnalysisRole.NetSales).ToHashSet();
            previousPeriodSales = previousIncomeData.Where(x => netSalesIds.Contains(x.AccountId))
                .Sum(x => Signed(accountById[x.AccountId], x.Debit, x.Credit));
        }

        // Production KPIs are available in the dedicated manufacturing workspace.
        // Do not execute several production-table scans on every financial-ratios request.

        var cashAccountIds = MappedAccountIds(FinanceAnalysisRole.CashEquivalent).ToHashSet();
        var cashFlowRoles = new HashSet<FinanceAnalysisRole>
        {
            FinanceAnalysisRole.CashFlowOperating,
            FinanceAnalysisRole.CashFlowInvesting,
            FinanceAnalysisRole.CashFlowFinancing,
            FinanceAnalysisRole.CapitalExpenditure
        };
        var cashFlowRoleByAccount = activeMappings.Values
            .Where(m => cashFlowRoles.Contains(m.Role))
            .GroupBy(m => m.AccountId)
            .ToDictionary(g => g.Key, g =>
            {
                var roles = g.Select(x => x.Role).Distinct().ToArray();
                return roles.Length == 1 ? (FinanceAnalysisRole?)roles[0] : null;
            });
        // Aggregate at the database by voucher/account instead of transferring every
        // journal line to the web process. Preserve the sum of absolute movements so
        // counterpart allocation remains mathematically equivalent when duplicate lines exist.
        var cashMovementRows = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= FromDate && journal.JournalDate <= ToDate
                && !closingJournalIds.Contains(journal.Id)
            group line by new { journal.Id, line.AccountId } into grouped
            select new
            {
                grouped.Key.Id,
                grouped.Key.AccountId,
                Debit = grouped.Sum(x => x.Debit),
                Credit = grouped.Sum(x => x.Credit),
                AbsoluteMovement = grouped.Sum(x => Math.Abs(x.Debit - x.Credit))
            })
            .ToListAsync(ct);
        var cashFlowLines = cashMovementRows.Select(x => new CashFlowLedgerLine(
            x.Id, x.AccountId, x.Debit, x.Credit,
            accountById[x.AccountId].Nature == FinanceAccountNature.Debit,
            cashAccountIds.Contains(x.AccountId),
            cashFlowRoleByAccount.GetValueOrDefault(x.AccountId),
            x.AbsoluteMovement)).ToArray();
        CashFlowStatement = CashFlowStatementCalculator.Calculate(cashFlowLines);
        OpeningCashBalance = cashAccountIds.Count > 0
            ? cashAccountIds.Sum(id => AccountBalance(id, false)) : null;
        ClosingCashBalance = cashAccountIds.Count > 0
            ? cashAccountIds.Sum(id => AccountBalance(id, true)) : null;
        CashFlowReconciliationDifference = OpeningCashBalance.HasValue && ClosingCashBalance.HasValue
            ? ClosingCashBalance.Value - OpeningCashBalance.Value - CashFlowStatement.NetChangeInCash : null;

        Ratios = FinanceRatioCalculator.Calculate(new FinanceRatioInputs(
            CurrentAssets: currentAssets,
            Inventory: End(FinanceAnalysisRole.Inventory),
            CashAndCashEquivalents: End(FinanceAnalysisRole.CashEquivalent),
            CurrentLiabilities: currentLiabilities,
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
            MarketCapitalization: null, EarningsAttributableToOwners: earningsAttributable,
            SalesForMarketMultiple: netSales, DividendsDeclared: dividendsDeclared, NetIncomeForDividend: netProfit,
            AverageWorkingCapital: averageWorkingCapital, OperatingExpenses: HasRoleMapping(FinanceAnalysisRole.OperatingExpenses) ? operatingExpenses : null,
            RetainedEarnings: retainedEarnings, DepreciationAndAmortization: depreciation, TaxExpense: taxExpense,
            InterestBearingDebt: interestBearingDebt,
            OperatingCashFlow: cashAccountIds.Count > 0 && CashFlowStatement?.UnclassifiedJournalCount == 0 ? CashFlowStatement.OperatingCashFlow : null,
            CapitalExpenditures: cashAccountIds.Count > 0 && CashFlowStatement?.UnclassifiedJournalCount == 0 ? CashFlowStatement.CapitalExpenditures : null,
            ProfitBeforeTax: profitBeforeTax, PreviousPeriodSales: previousPeriodSales,
            PreviousPeriodNetProfit: previousPeriodNetProfit, PreviousPeriodTotalAssets: previousPeriodTotalAssets,
            Wacc: null, Nopat: nopat, InvestedCapital: investedCapital));

        CategoryOptions = BuildCategoryOptions();
        BalanceDifference = closingStatements.BalanceSheetDifference;
        return Page();
    }


    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken ct)
    {
        var pageResult = await OnGetAsync(ct);
        if (pageResult is not PageResult) return pageResult;
        var visibleRatios = Category == "overview" ? SummaryRatios : VisibleRatios;
        return new JsonResult(new {
            page = "ratios",
            overview = Category == "overview",
            selectedCategoryLabel = SelectedCategoryLabel,
            previousPeriodLabel = PreviousPeriodLabel,
            mappingFiscalPeriodId = MappingFiscalPeriodId,
            availableRatioCount = visibleRatios.Count(x => x.IsAvailable),
            unavailableRatioCount = visibleRatios.Count(x => !x.IsAvailable),
            ratios = visibleRatios.Select(x => new { x.Code, x.Name, x.Category, x.Value, x.Unit, x.IsAvailable, x.Interpretation, x.UnavailableReason, x.Formula })
        });
    }

    private async Task LoadManufacturingKpisAsync(int companyId, DateOnly fromDate, DateOnly toDate, CancellationToken ct)
    {
        var start = DateTime.SpecifyKind(fromDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endExclusive = DateTime.SpecifyKind(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var orders = await db.ProductionOrders.AsNoTracking()
            .Where(x => x.CompanyId == companyId &&
                ((x.StartedAtUtc != null && x.StartedAtUtc >= start && x.StartedAtUtc < endExclusive) ||
                 (x.CompletedAtUtc != null && x.CompletedAtUtc >= start && x.CompletedAtUtc < endExclusive) ||
                 (x.StartedAtUtc == null && x.CompletedAtUtc == null &&
                  x.PlannedStartUtc >= start && x.PlannedStartUtc < endExclusive)))
            .Select(x => new { x.Id, x.PlannedQuantity, x.GoodQuantity, x.ScrapQuantity, x.ReworkQuantity })
            .ToListAsync(ct);

        if (orders.Count == 0)
        {
            ManufacturingKpis = ManufacturingFinanceKpiCalculator.Calculate(
                new ManufacturingKpiInputs(0, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m));
            ManufacturingCosts = [];
            return;
        }

        var orderIds = orders.Select(x => x.Id).ToArray();
        var operationRows = await db.ProductionOperationEntries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && orderIds.Contains(x.ProductionOrderId) &&
                x.StartedAtUtc >= start && x.StartedAtUtc < endExclusive)
            .Select(x => new { x.LaborMinutes, x.MachineMinutes, x.DowntimeMinutes, x.EnergyKwh })
            .ToListAsync(ct);

        ManufacturingKpis = ManufacturingFinanceKpiCalculator.Calculate(new ManufacturingKpiInputs(
            orders.Count,
            orders.Sum(x => x.PlannedQuantity),
            orders.Sum(x => x.GoodQuantity),
            orders.Sum(x => x.ScrapQuantity),
            orders.Sum(x => x.ReworkQuantity),
            0m,
            operationRows.Sum(x => x.LaborMinutes),
            operationRows.Sum(x => x.MachineMinutes),
            operationRows.Sum(x => x.DowntimeMinutes),
            operationRows.Sum(x => x.EnergyKwh)));

        var materialRows = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == companyId && orderIds.Contains(x.ProductionOrderId) &&
                x.IssuedAtUtc >= start && x.IssuedAtUtc < endExclusive)
            .GroupBy(x => x.CurrencyCode)
            .Select(g => new { CurrencyCode = g.Key, Amount = g.Sum(x => x.ExtendedCost) })
            .ToListAsync(ct);

        var conversionRows = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && orderIds.Contains(x.ProductionOrderId) &&
                x.OccurredAtUtc >= start && x.OccurredAtUtc < endExclusive)
            .GroupBy(x => x.CurrencyCode)
            .Select(g => new { CurrencyCode = g.Key, Amount = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        var currencies = materialRows.Select(x => x.CurrencyCode)
            .Concat(conversionRows.Select(x => x.CurrencyCode))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToArray();
        var goodQuantity = orders.Sum(x => x.GoodQuantity);
        ManufacturingCosts = currencies.Select(currency =>
        {
            var material = materialRows.Where(x => string.Equals(x.CurrencyCode, currency, StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
            var conversion = conversionRows.Where(x => string.Equals(x.CurrencyCode, currency, StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
            var total = material + conversion;
            return new ManufacturingCostKpiRow(currency, material, conversion, total,
                goodQuantity > 0m ? total / goodQuantity : null);
        }).ToArray();
    }

    private IReadOnlyList<RatioCategoryOption> BuildCategoryOptions()
    {
        var definitions = new (string Key, string Label, string[] Categories)[]
        {
            ("overview", "خلاصه مدیریتی", []),
            ("liquidity", "نقدینگی", ["نقدینگی"]),
            ("activity", "فعالیت و چرخه عملیات", ["فعالیت"]),
            ("solvency", "اهرم و ساختار سرمایه", ["اهرم مالی", "ساختار سرمایه"]),
            ("profitability", "سودآوری", ["سودآوری"]),
            ("dupont", "تحلیل DuPont و ارزش‌آفرینی", ["تحلیل DuPont", "ارزش‌آفرینی"]),
            ("cashflow", "جریان نقدی و پوشش تعهدات", ["جریان نقدی"]),
            ("growth", "رشد و روند", ["رشد"]),
            ("advanced", "مدل‌های پیشرفته", ["مدل‌های پیشرفته"]),
            ("market", "ارزش بازار", ["ارزش بازار"]),
            ("policy", "سیاست تقسیم سود", ["سیاست تقسیم سود"]),
            ("all", "همه شاخص‌ها", Ratios.Select(x => x.Category).Distinct().ToArray())
        };
        return definitions.Select(d => new RatioCategoryOption(
            d.Key, d.Label, d.Categories,
            d.Key == "overview" ? AvailableRatioCount :
            d.Categories.Contains("ALL") ? Ratios.Count :
            Ratios.Count(x => d.Categories.Contains(x.Category))))
            .ToArray();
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
        FinanceAnalysisRole.RetainedEarnings => "سود انباشته",
        FinanceAnalysisRole.DepreciationAndAmortization => "استهلاک و amortization",
        FinanceAnalysisRole.IncomeTaxExpense => "هزینه مالیات بر درآمد",
        FinanceAnalysisRole.InterestBearingDebt => "بدهی بهره‌دار",
        FinanceAnalysisRole.CashFlowOperating => "جریان نقد عملیاتی",
        FinanceAnalysisRole.CashFlowInvesting => "جریان نقد سرمایه‌گذاری (غیر از خرید دارایی ثابت)",
        FinanceAnalysisRole.CashFlowFinancing => "جریان نقد تأمین مالی",
        FinanceAnalysisRole.CapitalExpenditure => "خرید دارایی ثابت و مخارج سرمایه‌ای",
        FinanceAnalysisRole.PayablesControl => "حساب کنترل پرداختنی تأمین‌کنندگان",
        FinanceAnalysisRole.InventoryControl => "حساب کنترل موجودی خرید",
        FinanceAnalysisRole.OperatingExpensesControl => "حساب کنترل هزینه خدمات خرید",
        FinanceAnalysisRole.InputTaxControl => "حساب کنترل مالیات خرید",
        _ => role.ToString()
    };

    public static bool IsAssignableRole(FinanceAnalysisRole role) => role is
        FinanceAnalysisRole.CurrentAsset or FinanceAnalysisRole.Inventory or
        FinanceAnalysisRole.CashEquivalent or FinanceAnalysisRole.CurrentLiability or
        FinanceAnalysisRole.NetSales or FinanceAnalysisRole.CostOfGoodsSold or
        FinanceAnalysisRole.InterestExpense or FinanceAnalysisRole.Receivables or
        FinanceAnalysisRole.FixedAssets or FinanceAnalysisRole.Payables or
        FinanceAnalysisRole.CreditSales or FinanceAnalysisRole.CreditPurchases or
        FinanceAnalysisRole.OperatingExpenses or FinanceAnalysisRole.RetainedEarnings or
        FinanceAnalysisRole.DepreciationAndAmortization or FinanceAnalysisRole.IncomeTaxExpense or
        FinanceAnalysisRole.InterestBearingDebt or FinanceAnalysisRole.CashFlowOperating or
        FinanceAnalysisRole.CashFlowInvesting or FinanceAnalysisRole.CashFlowFinancing or
        FinanceAnalysisRole.CapitalExpenditure;
}
