using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceRatioCalculatorTests
{
    private static FinanceRatioInputs Sample() => new(
        CurrentAssets: 600m, Inventory: 200m, CashAndCashEquivalents: 100m,
        CurrentLiabilities: 300m, TotalAssets: 1500m, TotalLiabilities: 900m,
        TotalEquity: 600m, NetSales: 1200m, CostOfGoodsSold: 720m,
        GrossProfit: 480m, OperatingProfit: 180m, NetProfit: 120m,
        InterestExpense: 30m, AverageInventory: 180m, AverageReceivables: 150m,
        NetCreditSales: 900m, AverageFixedAssets: 600m, AverageTotalAssets: 1400m,
        AverageEquity: 550m, AveragePayables: 90m, NetCreditPurchases: 540m,
        PeriodDays: 360);

    [Fact]
    public void CalculatesCoreRatiosFromPeriodAwareInputs()
    {
        var ratios = FinanceRatioCalculator.Calculate(Sample()).ToDictionary(x => x.Code);
        Assert.Equal(2m, ratios["CURRENT"].Value);
        Assert.Equal(4m / 3m, ratios["QUICK"].Value);
        Assert.Equal(60m, ratios["DSO"].Value);
        Assert.Equal(60m, ratios["DPO"].Value);
        Assert.Equal(6m, ratios["RECEIVABLE_TURNOVER"].Value);
        Assert.Equal(6m, ratios["PAYABLE_TURNOVER"].Value);
        Assert.Equal(90m, ratios["INVENTORY_DAYS"].Value);
        Assert.Equal(150m, ratios["OPERATING_CYCLE"].Value);
        Assert.Equal(90m, ratios["CASH_CONVERSION_CYCLE"].Value);
        Assert.Equal(60m, ratios["DEBT_ASSETS"].Value);
        Assert.Equal(10m, ratios["NET_MARGIN"].Value);
        Assert.InRange(ratios["ROE"].Value!.Value, 21.81818181m, 21.81818182m);
    }

    [Fact]
    public void DoesNotInventMarketRatiosWithoutMarketData()
    {
        var ratios = FinanceRatioCalculator.Calculate(Sample()).ToDictionary(x => x.Code);
        Assert.False(ratios["PE"].IsAvailable);
        Assert.False(ratios["PS"].IsAvailable);
        Assert.False(ratios["PAYOUT"].IsAvailable);
        Assert.NotNull(ratios["PE"].UnavailableReason);
    }

    [Fact]
    public void ReturnsUnavailableWhenDenominatorIsZero()
    {
        var input = Sample() with
        {
            CurrentLiabilities = 0m,
            NetSales = 0m,
            CostOfGoodsSold = 0m,
            AverageEquity = 0m
        };
        var ratios = FinanceRatioCalculator.Calculate(input).ToDictionary(x => x.Code);
        Assert.Null(ratios["CURRENT"].Value);
        Assert.Null(ratios["NET_MARGIN"].Value);
        Assert.Null(ratios["ROE"].Value);
        Assert.Null(ratios["INVENTORY_DAYS"].Value);
        Assert.Null(ratios["CASH_CONVERSION_CYCLE"].Value);
    }

    [Fact]
    public void DoesNotCalculateRatiosWithNonPositiveDenominatorsOrTurnoverInputs()
    {
        var input = Sample() with
        {
            TotalAssets = -1500m,
            TotalEquity = -600m,
            NetSales = -1200m,
            CostOfGoodsSold = -720m,
            InterestExpense = -30m,
            AverageInventory = -180m,
            AverageReceivables = 150m,
            NetCreditSales = -900m,
            AverageFixedAssets = -600m,
            AverageTotalAssets = -1400m,
            AverageEquity = -550m,
            AveragePayables = 90m,
            NetCreditPurchases = -540m,
            MarketCapitalization = 1000m,
            EarningsAttributableToOwners = -20m,
            SalesForMarketMultiple = -1200m,
            DividendsDeclared = 10m,
            NetIncomeForDividend = -120m
        };

        var ratios = FinanceRatioCalculator.Calculate(input).ToDictionary(x => x.Code);

        Assert.False(ratios["INVENTORY_TURNOVER"].IsAvailable);
        Assert.False(ratios["DSO"].IsAvailable);
        Assert.Contains("فروش اعتباری", ratios["DSO"].UnavailableReason);
        Assert.False(ratios["DPO"].IsAvailable);
        Assert.Contains("خرید اعتباری", ratios["DPO"].UnavailableReason);
        Assert.False(ratios["FIXED_ASSET_TURNOVER"].IsAvailable);
        Assert.False(ratios["ASSET_TURNOVER"].IsAvailable);
        Assert.False(ratios["RECEIVABLE_TURNOVER"].IsAvailable);
        Assert.False(ratios["PAYABLE_TURNOVER"].IsAvailable);
        Assert.False(ratios["DEBT_ASSETS"].IsAvailable);
        Assert.False(ratios["DEBT_EQUITY"].IsAvailable);
        Assert.False(ratios["INTEREST_COVERAGE"].IsAvailable);
        Assert.False(ratios["GROSS_MARGIN"].IsAvailable);
        Assert.False(ratios["OPERATING_MARGIN"].IsAvailable);
        Assert.False(ratios["NET_MARGIN"].IsAvailable);
        Assert.False(ratios["ROA"].IsAvailable);
        Assert.False(ratios["ROE"].IsAvailable);
        Assert.False(ratios["PE"].IsAvailable);
        Assert.False(ratios["PS"].IsAvailable);
        Assert.False(ratios["PAYOUT"].IsAvailable);
        Assert.NotNull(ratios["ROE"].UnavailableReason);
    }

    [Fact]
    public void PreservesNegativeInterestCoverageWhenOperatingProfitIsNegative()
    {
        var input = Sample() with { OperatingProfit = -60m, InterestExpense = 30m };
        var ratio = FinanceRatioCalculator.Calculate(input).Single(x => x.Code == "INTEREST_COVERAGE");

        Assert.True(ratio.IsAvailable);
        Assert.Equal(-2m, ratio.Value);
    }

    [Fact]
    public void RejectsInvalidPeriodLength()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FinanceRatioCalculator.Calculate(Sample() with { PeriodDays = 0 }));
    }
}
