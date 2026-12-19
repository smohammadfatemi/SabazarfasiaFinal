using Xunit;

public sealed class OrderEconomicEvaluationTests
{
    private readonly OrderEconomicEvaluationService _service = new();
    private static OrderEconomicCase Sample() => new()
    {
        Code = "ORD-001", Title = "Sample order", CurrencyCode = "IRR", Quantity = 1000m,
        NetUnitPrice = 500000m, VariableUnitCost = 320000m, IncrementalFixedCost = 30000000m,
        OpportunityCost = 10000000m, FinancingCost = 5000000m, ExpectedRiskLoss = 0m,
        TargetProfit = 0m, WorkingCapitalNeed = 20000000m, AvailableLiquidity = 25000000m,
        BottleneckHoursRequired = 100m, BottleneckHoursAvailable = 120m,
        CapacityFeasible = true, DeliveryFeasible = true, HardBlocker = false
    };

    [Fact]
    public void Reproduces_Document_Four_Contribution_BreakEven_And_MinimumPrice_Example()
    {
        var result = _service.Evaluate(Sample());
        Assert.Equal(180000m, result.ContributionMarginPerUnit);
        Assert.Equal(180000000m, result.TotalContribution);
        Assert.Equal(45000000m, result.RelevantCostTotal);
        Assert.Equal(135000000m, result.ExpectedOrderProfit);
        Assert.Equal(250m, result.BreakEvenQuantity);
        Assert.Equal(750m, result.MarginOfSafetyQuantity);
        Assert.Equal(0.75m, result.MarginOfSafetyPercent);
        Assert.Equal(365000m, result.MinimumEconomicUnitPrice);
        Assert.Equal("ACCEPT", result.RecommendedDecision);
        Assert.Equal("PENDING_HUMAN_APPROVAL", result.ApprovalStatus);
        Assert.True(result.RequiresHumanApproval);
    }

    [Fact]
    public void Returns_Negotiate_When_Capacity_Is_Not_Feasible()
    {
        var item = Sample(); item.CapacityFeasible = false;
        Assert.Equal("NEGOTIATE", _service.Evaluate(item).RecommendedDecision);
    }

    [Fact]
    public void Returns_Review_When_A_Gate_Has_Not_Been_Confirmed()
    {
        var item = Sample(); item.DeliveryFeasible = null;
        Assert.Equal("REVIEW", _service.Evaluate(item).RecommendedDecision);
    }

    [Fact]
    public void Rejects_NonPositive_Contribution_Margin_And_Does_Not_Fabricate_BreakEven()
    {
        var item = Sample(); item.NetUnitPrice = 300000m;
        var result = _service.Evaluate(item);
        Assert.Equal("REJECT", result.RecommendedDecision);
        Assert.Null(result.BreakEvenQuantity);
        Assert.Null(result.MarginOfSafetyQuantity);
        Assert.Null(result.MarginOfSafetyPercent);
    }

    [Fact]
    public void Rejects_Hard_Technical_Legal_Or_Credit_Blocker()
    {
        var item = Sample(); item.HardBlocker = true;
        Assert.Equal("REJECT", _service.Evaluate(item).RecommendedDecision);
    }
}
