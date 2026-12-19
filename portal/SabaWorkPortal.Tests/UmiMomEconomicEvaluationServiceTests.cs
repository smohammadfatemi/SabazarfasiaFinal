using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomEconomicEvaluationServiceTests
{
    private readonly UmiMomEconomicEvaluationService _service = new();

    [Fact]
    public void Separates_Contribution_And_Deducts_All_Decision_Relevant_Costs()
    {
        var result = _service.Evaluate(new(1000m, 300m, 100m, 50m, 50m, 120m, 30m, 20m, 10m, 200m, 100m, null, null, null));
        Assert.Equal(500m, result.ContributionMargin);
        Assert.Equal(320m, result.IncrementalNetValue);
        Assert.Equal(36m, result.BreakEvenQuantity);
        Assert.Equal(64m, result.MarginOfSafetyPercent);
        Assert.Null(result.NetPresentValue);
    }

    [Fact]
    public void Shared_Overhead_Is_Disclosed_But_Not_Double_Count_Deducted()
    {
        var a = _service.Evaluate(new(1000m, 300m, 100m, 50m, 50m, 120m, 30m, 20m, 10m, 0m, 100m, null, null, null));
        var b = _service.Evaluate(new(1000m, 300m, 100m, 50m, 50m, 120m, 30m, 20m, 10m, 900m, 100m, null, null, null));
        Assert.Equal(a.IncrementalNetValue, b.IncrementalNetValue);
    }

    [Fact]
    public void Rejects_Negative_Costs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Evaluate(new(100m, -1m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 1m, null, null, null)));
    }

    [Fact]
    public void Rejects_NonPositive_Quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Evaluate(new(100m, 10m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, null, null, null)));
    }

    [Fact]
    public void BreakEven_Includes_Attributable_Fixed_Opportunity_Finance_And_Risk_Costs()
    {
        var result = _service.Evaluate(new(1000m, 300m, 100m, 50m, 50m, 200m, 40m, 30m, 10m, 500m, 100m, null, null, null));
        Assert.Equal(56m, result.BreakEvenQuantity);
    }

    [Fact]
    public void Negative_Contribution_Has_No_Finite_BreakEven_Quantity()
    {
        var result = _service.Evaluate(new(100m, 120m, 0m, 0m, 0m, 50m, 0m, 0m, 0m, 0m, 10m, null, null, null));
        Assert.Equal(0m, result.BreakEvenQuantity);
        Assert.Equal(-20m, result.ContributionMargin);
    }

    [Fact]
    public void Allows_Negative_Npv_As_A_Valid_Negative_Economic_Outcome()
    {
        var result = _service.Evaluate(new(100m, 120m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 10m, -20m, 100m, 100m));
        Assert.Equal(-20m, result.NetPresentValue);
    }
}
