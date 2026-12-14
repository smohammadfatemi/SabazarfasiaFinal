using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceRatioCalculatorCoverageTests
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
    public void CatalogContainsEightyTwoUniqueRatioDefinitions()
    {
        var ratios = FinanceRatioCalculator.Calculate(Sample());

        Assert.Equal(82, ratios.Count);
        Assert.Equal(82, ratios.Select(x => x.Code).Distinct(StringComparer.Ordinal).Count());
        Assert.All(ratios, ratio => Assert.False(string.IsNullOrWhiteSpace(ratio.Code)));
        Assert.All(ratios, ratio => Assert.False(string.IsNullOrWhiteSpace(ratio.Formula)));
    }

    [Fact]
    public void DuPontThreeAndFiveFactorModelsReconcileToReturnOnEquity()
    {
        var input = Sample() with
        {
            ProfitBeforeTax = 150m,
            TaxExpense = 30m
        };
        var ratios = FinanceRatioCalculator.Calculate(input).ToDictionary(x => x.Code);

        var roe = ratios["ROE"].Value!.Value;
        Assert.InRange(ratios["DUPONT_3_FACTOR"].Value!.Value, roe - 0.00000001m, roe + 0.00000001m);
        Assert.InRange(ratios["DUPONT_5_FACTOR"].Value!.Value, roe - 0.00000001m, roe + 0.00000001m);
        Assert.Equal(80m, ratios["TAX_BURDEN"].Value);
        Assert.InRange(ratios["INTEREST_BURDEN"].Value!.Value, 83.33333332m, 83.33333334m);
    }

    [Fact]
    public void CalculatesCashFlowAndEconomicValueRatiosFromExplicitInputs()
    {
        var input = Sample() with
        {
            OperatingCashFlow = 150m,
            CapitalExpenditures = 50m,
            InterestBearingDebt = 400m,
            Nopat = 126m,
            InvestedCapital = 700m,
            Wacc = 0.10m
        };
        var ratios = FinanceRatioCalculator.Calculate(input).ToDictionary(x => x.Code);

        Assert.Equal(0.5m, ratios["CFO_CURRENT_LIABILITIES"].Value);
        Assert.Equal(0.375m, ratios["CFO_DEBT"].Value);
        Assert.Equal(12.5m, ratios["CFO_MARGIN"].Value);
        Assert.Equal(5m, ratios["CFO_INTEREST_COVERAGE"].Value);
        Assert.Equal(3m, ratios["CAPEX_COVERAGE"].Value);
        Assert.InRange(ratios["FCF_MARGIN"].Value!.Value, 8.33333333m, 8.33333334m);
        Assert.Equal(18m, ratios["ROIC"].Value);
        Assert.Equal(56m, ratios["EVA"].Value);
    }

    [Fact]
    public void CalculatesGrowthMarketAndManufacturingRiskIndicatorsWithoutInventingMissingInputs()
    {
        var input = Sample() with
        {
            RetainedEarnings = 300m,
            DividendsDeclared = 30m,
            NetIncomeForDividend = 120m,
            MarketCapitalization = 2400m,
            EarningsAttributableToOwners = 120m,
            SalesForMarketMultiple = 1200m,
            PreviousPeriodSales = 1000m,
            PreviousPeriodNetProfit = 100m,
            PreviousPeriodTotalAssets = 1300m,
            AverageWorkingCapital = 300m,
            OperatingExpenses = 100m,
            DepreciationAndAmortization = 40m
        };
        var ratios = FinanceRatioCalculator.Calculate(input).ToDictionary(x => x.Code);

        Assert.Equal(20m, ratios["PE"].Value);
        Assert.Equal(2m, ratios["PS"].Value);
        Assert.Equal(25m, ratios["PAYOUT"].Value);
        Assert.Equal(20m, ratios["SALES_GROWTH"].Value);
        Assert.Equal(20m, ratios["NET_PROFIT_GROWTH"].Value);
        Assert.InRange(ratios["ASSET_GROWTH"].Value!.Value, 15.38461538m, 15.38461539m);
        Assert.InRange(ratios["ALTMAN_Z_PRIME"].Value!.Value, 1.76403999m, 1.76404001m);
        Assert.InRange(ratios["OPERATING_EXPENSE_RATIO"].Value!.Value, 8.33333333m, 8.33333334m);
        Assert.False(ratios["DEFENSIVE_INTERVAL"].IsAvailable);
        Assert.False(ratios["FIXED_CHARGE_COVERAGE"].IsAvailable);
        Assert.False(ratios["PIOTROSKI_F_SCORE"].IsAvailable);
        Assert.False(ratios["BENEISH_M_SCORE"].IsAvailable);
        Assert.False(ratios["EV_EBITDA"].IsAvailable);
        Assert.False(ratios["PRICE_TO_BOOK"].IsAvailable);
    }
}
