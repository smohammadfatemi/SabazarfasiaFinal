using Xunit;

public sealed class MarketOpportunityScoringTests
{
    private readonly MarketOpportunityScoringService _service = new();

    private static MarketOpportunity Sample() => new()
    {
        Code = "OPP-001", Title = "Industrial opportunity", Version = 1, ProductCode = "P1",
        MarketSegment = "INDUSTRIAL", RegionCode = "IR", UnitCode = "PCS", CurrencyCode = "IRR",
        ExpectedQuantity = 100m, ExpectedNetUnitPrice = 500m, VariableUnitCost = 300m,
        IncrementalCostIfWon = 1000m, AcquisitionCost = 5000m,
        WinProbability = 0.4m, WinProbabilityHorizonDays = 90,
        ProbabilityCalibrationStatus = "VALIDATED", ProbabilityModelVersion = "calibrated-model-1",
        CapacityStatus = "COMPATIBLE", RiskScore = 0.2m, UrgencyScore = 0.6m,
        DataQualityScore = 0.9m, HardBlocker = false
    };

    [Fact]
    public void Does_Not_Fabricate_Ev_Without_Calibrated_Win_Probability()
    {
        var item = Sample();
        item.WinProbability = null;
        item.WinProbabilityHorizonDays = null;
        item.ProbabilityCalibrationStatus = "UNAVAILABLE";
        item.ProbabilityModelVersion = null;

        var result = _service.Score(item);

        Assert.Equal(19000m, result.ExpectedContribution);
        Assert.Null(result.WinProbability);
        Assert.Null(result.ExpectedValue);
        Assert.Null(result.ActionPriorityScore);
        Assert.Equal("REVIEW", result.RecommendedAction);
    }

    [Fact]
    public void Computes_Doc08_Expected_Value_But_Does_Not_Auto_Rank_Without_Approved_APS_Weights()
    {
        var result = _service.Score(Sample());
        Assert.Equal(19000m, result.ExpectedContribution);
        Assert.Equal(2600m, result.ExpectedValue);
        Assert.Equal(0.4m, result.WinProbability);
        Assert.Equal(90, result.WinProbabilityHorizonDays);
        Assert.Equal("REVIEW", result.RecommendedAction);
        Assert.Null(result.ActionPriorityScore);
        Assert.Contains(result.Reasons, x => x.Contains("APS"));
    }

    [Fact]
    public void Hard_Blocker_Overrides_Positive_Economic_Value()
    {
        var item = Sample(); item.HardBlocker = true;
        Assert.Equal("STOP", _service.Score(item).RecommendedAction);
    }

    [Fact]
    public void Capacity_Incompatibility_Requires_Negotiation()
    {
        var item = Sample(); item.CapacityStatus = "INCOMPATIBLE";
        Assert.Equal("NEGOTIATE", _service.Score(item).RecommendedAction);
    }

    [Fact]
    public void Negative_Expected_Value_Requires_Negotiation()
    {
        var item = Sample(); item.AcquisitionCost = 10000m;
        Assert.Equal("NEGOTIATE", _service.Score(item).RecommendedAction);
    }
}
