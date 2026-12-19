using Xunit;

public sealed class StandaloneFeasibilityTests
{
    private readonly InvestmentEvaluationService _service = new();

    [Fact]
    public void Computes_Expected_Npv_Loss_Probability_And_Weighted_Cvar()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, DiscountRatePerPeriod = 0m, CvarConfidence = 0.9m,
            Scenarios =
            [
                new InvestmentScenario { Code = "BASE", Probability = 0.7m, Periods = [new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m }, new InvestmentPeriod { PeriodNumber = 2, Revenue = 160m }] },
                new InvestmentScenario { Code = "STRESS", Probability = 0.3m, Periods = [new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m }, new InvestmentPeriod { PeriodNumber = 2, Revenue = 70m }] }
            ] };
        var result = _service.Evaluate(project);
        Assert.True(result.IsComplete);
        Assert.Equal(33m, result.ExpectedNpv);
        Assert.Equal(0.3m, result.ProbabilityOfLoss);
        Assert.Equal(9m, result.ExpectedLoss);
        Assert.Equal(30m, result.CvarLoss);
    }

    [Fact]
    public void Refuses_To_Calculate_When_A_Scenario_Period_Is_Missing()
    {
        var project = new InvestmentProject { HorizonPeriods = 2,
            Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [new InvestmentPeriod { PeriodNumber = 1 }] }] };
        var result = _service.Evaluate(project);
        Assert.False(result.IsComplete);
        Assert.Null(result.ExpectedNpv);
        Assert.NotEmpty(result.MissingInputs);
    }

    [Fact]
    public void Derives_Net_Cash_Flow_From_Explicit_Drivers()
    {
        var period = new InvestmentPeriod { Revenue = 500m, VariableOperatingCost = 180m, FixedOperatingCost = 70m,
            CapitalExpenditure = 100m, TaxPaid = 20m, ChangeInWorkingCapital = 30m, OtherNetCashFlow = 5m };
        Assert.Equal(105m, period.NetCashFlow);
    }
}