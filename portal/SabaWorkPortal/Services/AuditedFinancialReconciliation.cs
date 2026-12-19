namespace SabaWorkPortal.Services;

public sealed record AuditedFinancialFigureSet(
    decimal TotalAssets,
    decimal NonCurrentAssets,
    decimal CurrentAssets,
    decimal TotalLiabilities,
    decimal CurrentLiabilities,
    decimal TotalEquity,
    decimal NetSales,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal OperatingProfit,
    decimal NetProfit);

public sealed record AuditedFinancialVariance(
    string Key,
    string Label,
    decimal AuditedValue,
    decimal LedgerValue)
{
    public decimal Difference => LedgerValue - AuditedValue;
    public bool MatchesExactly => Difference == 0m;
    public decimal? DifferencePercent => AuditedValue == 0m
        ? null
        : Difference / Math.Abs(AuditedValue) * 100m;
}

public sealed record AuditedFinancialReconciliationResult(
    IReadOnlyList<AuditedFinancialVariance> Variances,
    decimal AuditedBalanceDifference,
    decimal LedgerBalanceDifference)
{
    public bool AuditedStatementBalances => AuditedBalanceDifference == 0m;
    public bool LedgerStatementBalances => LedgerBalanceDifference == 0m;
    public bool AllFiguresMatch => Variances.All(x => x.MatchesExactly);
}

public static class AuditedFinancialReconciliation
{
    public static IReadOnlyDictionary<string, int> MapStatementPages(int incomeStatementPage, int balanceSheetPage)
    {
        if (incomeStatementPage < 1) throw new ArgumentOutOfRangeException(nameof(incomeStatementPage));
        if (balanceSheetPage < 1) throw new ArgumentOutOfRangeException(nameof(balanceSheetPage));

        return new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["totalAssets"] = balanceSheetPage,
            ["nonCurrentAssets"] = balanceSheetPage,
            ["currentAssets"] = balanceSheetPage,
            ["totalLiabilities"] = balanceSheetPage,
            ["currentLiabilities"] = balanceSheetPage,
            ["totalEquity"] = balanceSheetPage,
            ["netSales"] = incomeStatementPage,
            ["costOfGoodsSold"] = incomeStatementPage,
            ["grossProfit"] = incomeStatementPage,
            ["operatingProfit"] = incomeStatementPage,
            ["netProfit"] = incomeStatementPage
        };
    }

    public static AuditedFinancialReconciliationResult Compare(
        AuditedFinancialFigureSet audited,
        AuditedFinancialFigureSet ledger)
    {
        ArgumentNullException.ThrowIfNull(audited);
        ArgumentNullException.ThrowIfNull(ledger);

        var rows = new[]
        {
            new AuditedFinancialVariance("totalAssets", "جمع دارایی‌ها", audited.TotalAssets, ledger.TotalAssets),
            new AuditedFinancialVariance("nonCurrentAssets", "دارایی‌های غیرجاری", audited.NonCurrentAssets, ledger.NonCurrentAssets),
            new AuditedFinancialVariance("currentAssets", "دارایی‌های جاری", audited.CurrentAssets, ledger.CurrentAssets),
            new AuditedFinancialVariance("totalLiabilities", "جمع بدهی‌ها", audited.TotalLiabilities, ledger.TotalLiabilities),
            new AuditedFinancialVariance("currentLiabilities", "بدهی‌های جاری", audited.CurrentLiabilities, ledger.CurrentLiabilities),
            new AuditedFinancialVariance("totalEquity", "حقوق مالکانه", audited.TotalEquity, ledger.TotalEquity),
            new AuditedFinancialVariance("netSales", "فروش خالص", audited.NetSales, ledger.NetSales),
            new AuditedFinancialVariance("costOfGoodsSold", "بهای تمام‌شده", audited.CostOfGoodsSold, ledger.CostOfGoodsSold),
            new AuditedFinancialVariance("grossProfit", "سود ناخالص", audited.GrossProfit, ledger.GrossProfit),
            new AuditedFinancialVariance("operatingProfit", "سود عملیاتی", audited.OperatingProfit, ledger.OperatingProfit),
            new AuditedFinancialVariance("netProfit", "سود خالص", audited.NetProfit, ledger.NetProfit)
        };

        return new AuditedFinancialReconciliationResult(
            rows,
            audited.TotalAssets - audited.TotalLiabilities - audited.TotalEquity,
            ledger.TotalAssets - ledger.TotalLiabilities - ledger.TotalEquity);
    }
}
