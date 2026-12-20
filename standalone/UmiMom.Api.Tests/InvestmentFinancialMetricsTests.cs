using Xunit;

public sealed class InvestmentFinancialMetricsTests
{
    private readonly InvestmentEvaluationService _service = new();

    private static InvestmentProject BaseProject(params InvestmentPeriod[] periods)
    {
        var project = new InvestmentProject
        {
            Code = "FIN-001", Title = "Financial metrics", CurrencyCode = "IRR",
            HorizonPeriods = periods.Length, DiscountRatePerPeriod = 0.1m,
            CvarConfidence = 0.95m, FinanceRatePerPeriod = 0.1m, ReinvestmentRatePerPeriod = 0.1m
        };
        var scenario = new InvestmentScenario { Code = "BASE", Name = "Base", Probability = 1m };
        for (var i = 0; i < periods.Length; i++)
        {
            periods[i].PeriodNumber = i + 1;
            scenario.Periods.Add(periods[i]);
        }
        project.Scenarios.Add(scenario);
        return project;
    }

    [Fact]
    public void Computes_Irr_Mirr_Payback_Discounted_Payback_And_Profitability_Index()
    {
        var project = BaseProject(
            new InvestmentPeriod { CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { Revenue = 60m, TaxPaid = 0m },
            new InvestmentPeriod { Revenue = 60m, TaxPaid = 0m });

        var result = _service.Evaluate(project);
        var scenario = Assert.Single(result.Scenarios);

        Assert.True(result.IsComplete);
        Assert.Equal(4.132231m, result.ExpectedNpv!.Value, 5);
        Assert.Equal(1.666667m, scenario.PaybackPeriod!.Value, 5);
        Assert.Equal(1.916667m, scenario.DiscountedPaybackPeriod!.Value, 5);
        Assert.Equal(1.041322m, scenario.ProfitabilityIndex!.Value, 5);
        Assert.NotNull(scenario.Irr);
        Assert.NotNull(scenario.Mirr);
        Assert.NotEqual(scenario.Irr, scenario.Mirr);
    }

    [Fact]
    public void Computes_Minimum_Dscr_And_Equity_Irr_When_Financing_Schedule_Is_Complete()
    {
        var project = BaseProject(
            new InvestmentPeriod { Revenue = 100m, VariableOperatingCost = 20m, FixedOperatingCost = 10m,
                CapitalExpenditure = 200m, TaxPaid = 5m, ChangeInWorkingCapital = 10m,
                DebtDrawdown = 50m, InterestExpense = 5m, PrincipalRepayment = 10m, MaintenanceCapitalExpenditure = 5m },
            new InvestmentPeriod { Revenue = 80m, VariableOperatingCost = 20m, FixedOperatingCost = 10m,
                TaxPaid = 5m, DebtDrawdown = 0m, InterestExpense = 5m, PrincipalRepayment = 20m,
                MaintenanceCapitalExpenditure = 0m });

        var scenario = Assert.Single(_service.Evaluate(project).Scenarios);

        Assert.True(scenario.FinancingMetricsComplete);
        Assert.Equal(1.8m, scenario.MinimumDscr!.Value, 5);
        Assert.NotNull(scenario.EquityIrr);
    }

    [Fact]
    public void Leaves_Financing_Metrics_Unknown_When_Schedule_Inputs_Are_Missing()
    {
        var project = BaseProject(
            new InvestmentPeriod { CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { Revenue = 120m, TaxPaid = 0m });

        var scenario = Assert.Single(_service.Evaluate(project).Scenarios);

        Assert.False(scenario.FinancingMetricsComplete);
        Assert.Null(scenario.MinimumDscr);
        Assert.Null(scenario.EquityIrr);
    }

    [Fact]
    public void Does_Not_Claim_A_Unique_Irr_For_Nonconventional_Cash_Flows()
    {
        var project = BaseProject(
            new InvestmentPeriod { CapitalExpenditure = 100m, TaxPaid = 0m },
            new InvestmentPeriod { Revenue = 230m, TaxPaid = 0m },
            new InvestmentPeriod { CapitalExpenditure = 132m, TaxPaid = 0m });

        var scenario = Assert.Single(_service.Evaluate(project).Scenarios);
        Assert.Null(scenario.Irr);
    }
}
