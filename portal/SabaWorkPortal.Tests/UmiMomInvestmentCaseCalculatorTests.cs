using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomInvestmentCaseCalculatorTests
{
    private readonly UmiMomInvestmentCaseCalculator _calculator = new(new UmiMomProjectFeasibilityService());

    [Fact]
    public void Derives_Net_Cash_Flow_From_Explicit_Drivers()
    {
        var item = new UmiMomInvestmentPeriod { PeriodNumber = 1, Revenue = 500m, VariableOperatingCost = 180m, FixedOperatingCost = 70m, CapitalExpenditure = 100m, TaxPaid = 20m, ChangeInWorkingCapital = 30m, OtherNetCashFlow = 5m };
        Assert.Equal(105m, item.NetCashFlow);
    }

    [Fact]
    public void Calculates_Probability_Weighted_Npv_From_Scenario_Drivers()
    {
        var item = new UmiMomInvestmentCase
        {
            HorizonPeriods = 2, DiscountRatePerPeriod = 0m, CvarConfidence = 0.9m,
            Scenarios =
            [
                new UmiMomInvestmentScenario { ScenarioCode = "BASE", Probability = 0.7m, Periods = [new UmiMomInvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m }, new UmiMomInvestmentPeriod { PeriodNumber = 2, Revenue = 160m }] },
                new UmiMomInvestmentScenario { ScenarioCode = "STRESS", Probability = 0.3m, Periods = [new UmiMomInvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m }, new UmiMomInvestmentPeriod { PeriodNumber = 2, Revenue = 70m }] }
            ]
        };
        var result = _calculator.Evaluate(item);
        Assert.Equal(33m, result.ExpectedNpv);
        Assert.Equal(0.3m, result.ProbabilityOfLoss);
        Assert.Equal(9m, result.ExpectedLoss);
    }

    [Fact]
    public void Rejects_Missing_Period_Instead_Of_Treating_It_As_Zero()
    {
        var item = new UmiMomInvestmentCase { HorizonPeriods = 2, Scenarios = [new UmiMomInvestmentScenario { ScenarioCode = "BASE", Probability = 1m, Periods = [new UmiMomInvestmentPeriod { PeriodNumber = 1 }] }] };
        Assert.Throws<ArgumentException>(() => _calculator.Evaluate(item));
    }
}
