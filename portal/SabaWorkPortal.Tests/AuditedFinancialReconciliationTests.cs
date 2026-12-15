using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class AuditedFinancialReconciliationTests
{
    [Fact]
    public void ExactAuditedAndLedgerFiguresMatchAndBothBalanceSheetsMustBalance()
    {
        var figures = new AuditedFinancialFigureSet(
            1_299_888_739_929m,
            97_563_733_442m,
            1_202_325_006_487m,
            1_142_123_669_387m,
            1_135_391_083_496m,
            157_765_070_542m,
            2_437_056_420_000m,
            1_978_037_655_377m,
            459_018_764_623m,
            158_688_903_257m,
            27_009_034_396m);

        var result = AuditedFinancialReconciliation.Compare(figures, figures);

        Assert.True(result.AuditedStatementBalances);
        Assert.True(result.LedgerStatementBalances);
        Assert.True(result.AllFiguresMatch);
        Assert.All(result.Variances, row => Assert.True(row.MatchesExactly));
        Assert.Equal(0m, result.AuditedBalanceDifference);
        Assert.Equal(0m, result.LedgerBalanceDifference);
    }

    [Fact]
    public void ReportsEachDifferenceWithoutChangingEitherSourceFigureSet()
    {
        var audited = new AuditedFinancialFigureSet(
            100m, 20m, 80m, 60m, 40m, 40m,
            200m, 120m, 80m, 30m, 10m);
        var ledger = audited with { TotalAssets = 110m, NetProfit = 15m };

        var result = AuditedFinancialReconciliation.Compare(audited, ledger);

        Assert.False(result.AllFiguresMatch);
        Assert.Equal(10m, result.Variances.Single(x => x.Key == "totalAssets").Difference);
        Assert.Equal(5m, result.Variances.Single(x => x.Key == "netProfit").Difference);
        Assert.Equal(100m, audited.TotalAssets);
        Assert.Equal(110m, ledger.TotalAssets);
    }

    [Fact]
    public void IdentifiesUnbalancedAuditedStatementSeparatelyFromLedgerVariances()
    {
        var audited = new AuditedFinancialFigureSet(
            101m, 20m, 81m, 60m, 40m, 40m,
            200m, 120m, 80m, 30m, 10m);
        var ledger = audited with { TotalAssets = 100m };

        var result = AuditedFinancialReconciliation.Compare(audited, ledger);

        Assert.False(result.AuditedStatementBalances);
        Assert.True(result.LedgerStatementBalances);
        Assert.Equal(1m, result.AuditedBalanceDifference);
        Assert.Equal(0m, result.LedgerBalanceDifference);
    }
    [Fact]
    public void MapsAllElevenAuditedFiguresToTheirFinancialStatementPages()
    {
        var pages = AuditedFinancialReconciliation.MapStatementPages(incomeStatementPage: 8, balanceSheetPage: 9);

        Assert.Equal(11, pages.Count);
        Assert.Equal(9, pages["totalAssets"]);
        Assert.Equal(9, pages["nonCurrentAssets"]);
        Assert.Equal(9, pages["currentAssets"]);
        Assert.Equal(9, pages["totalLiabilities"]);
        Assert.Equal(9, pages["currentLiabilities"]);
        Assert.Equal(9, pages["totalEquity"]);
        Assert.Equal(8, pages["netSales"]);
        Assert.Equal(8, pages["costOfGoodsSold"]);
        Assert.Equal(8, pages["grossProfit"]);
        Assert.Equal(8, pages["operatingProfit"]);
        Assert.Equal(8, pages["netProfit"]);
    }

    [Fact]
    public void RejectsMissingOrInvalidStatementPageReferences()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AuditedFinancialReconciliation.MapStatementPages(0, 9));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AuditedFinancialReconciliation.MapStatementPages(8, 0));
    }

}
