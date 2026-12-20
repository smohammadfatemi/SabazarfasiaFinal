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
                new InvestmentScenario { Code = "BASE", Probability = 0.7m, Periods = [new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m }, new InvestmentPeriod { PeriodNumber = 2, Revenue = 160m, TaxPaid = 0m }] },
                new InvestmentScenario { Code = "STRESS", Probability = 0.3m, Periods = [new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m }, new InvestmentPeriod { PeriodNumber = 2, Revenue = 70m, TaxPaid = 0m }] }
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
    public void Does_Not_Assume_Zero_When_Tax_Is_Unknown()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m }, new InvestmentPeriod { PeriodNumber = 2, Revenue = 150m }] }] };
        var result = _service.Evaluate(project);
        Assert.False(result.IsComplete);
        Assert.Null(result.ExpectedNpv);
        Assert.Contains(result.MissingInputs, x => x.Contains("tax", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Calculates_Tax_From_Taxable_Income_When_Tax_Paid_Is_Not_Provided()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, TaxRate = 0.25m, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [
            new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { PeriodNumber = 2, Revenue = 200m, VariableOperatingCost = 40m, FixedOperatingCost = 20m, DepreciationExpense = 40m, InterestExpense = 20m }
        ] }] };
        var result = _service.Evaluate(project);
        Assert.True(result.IsComplete);
        Assert.Equal(15m, result.ExpectedNpv);
        Assert.Equal(25m, result.Scenarios[0].TaxTrace[1].TaxPaid);
        Assert.Equal(100m, result.Scenarios[0].TaxTrace[1].TaxableIncome);
        Assert.Equal(20m, result.Scenarios[0].TaxTrace[1].EquityTaxPaid);
        Assert.Equal(80m, result.Scenarios[0].TaxTrace[1].EquityTaxableIncome);
        Assert.Equal("rate_based", result.Scenarios[0].TaxTrace[1].Method);
    }

    [Fact]
    public void Explicit_Tax_Paid_Overrides_Rate_Based_Calculation()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, TaxRate = 0.25m, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [
            new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { PeriodNumber = 2, Revenue = 200m, VariableOperatingCost = 40m, FixedOperatingCost = 20m, TaxPaid = 10m }
        ] }] };
        var result = _service.Evaluate(project);
        Assert.True(result.IsComplete);
        Assert.Equal(30m, result.ExpectedNpv);
        Assert.Equal("manual", result.Scenarios[0].TaxTrace[1].Method);
    }

    [Fact]
    public void Refuses_Automatic_Tax_When_Depreciation_Or_Interest_Is_Unknown()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, TaxRate = 0.2m, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [
            new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { PeriodNumber = 2, Revenue = 200m }
        ] }] };
        var result = _service.Evaluate(project);
        Assert.False(result.IsComplete);
        Assert.Contains(result.MissingInputs, x => x.Contains("depreciation"));
    }

    [Fact]
    public void Rejects_Tax_Rates_Outside_Zero_To_One()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, TaxRate = 1.01m, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [
            new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { PeriodNumber = 2, Revenue = 200m, TaxPaid = 0m }
        ] }] };
        var result = _service.Evaluate(project);
        Assert.False(result.IsComplete);
        Assert.Contains(result.MissingInputs, x => x.Contains("Tax rate"));
    }

    [Fact]
    public void Operating_Tax_Does_Not_Require_Interest_And_Floors_Losses_At_Zero()
    {
        var project = new InvestmentProject { HorizonPeriods = 2, TaxRate = 0.2m, Scenarios = [new InvestmentScenario { Code = "BASE", Probability = 1m, Periods = [
            new InvestmentPeriod { PeriodNumber = 1, CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { PeriodNumber = 2, Revenue = 100m, DepreciationExpense = 120m }
        ] }] };
        var result = _service.Evaluate(project);
        Assert.True(result.IsComplete);
        Assert.Equal(0m, result.ExpectedNpv);
        Assert.Equal(0m, result.Scenarios[0].TaxTrace[1].TaxPaid);
        Assert.Null(result.Scenarios[0].TaxTrace[1].EquityTaxPaid);
    }

    [Fact]
    public void Derives_Net_Cash_Flow_From_Explicit_Drivers()
    {
        var period = new InvestmentPeriod { Revenue = 500m, VariableOperatingCost = 180m, FixedOperatingCost = 70m,
            CapitalExpenditure = 100m, TaxPaid = 20m, ChangeInWorkingCapital = 30m, OtherNetCashFlow = 5m };
        Assert.Equal(105m, period.NetCashFlow);
    }
}