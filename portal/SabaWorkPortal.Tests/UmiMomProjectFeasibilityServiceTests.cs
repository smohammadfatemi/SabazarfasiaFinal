using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomProjectFeasibilityServiceTests
{
    private readonly UmiMomProjectFeasibilityService _service = new();

    [Fact]
    public void Calculates_Npv_Irr_And_Peak_Cash_Deficit_From_Period_Flows()
    {
        var result = _service.Evaluate(
            [new("BASE", 1m, [-100m, 60m, 60m])], 0m);

        Assert.Equal(20m, result.ExpectedNpv);
        Assert.Equal(0m, result.ProbabilityOfLoss);
        Assert.Equal(100m, result.Scenarios[0].PeakCashDeficit);
        Assert.Equal(100m, result.Scenarios[0].WorkingCapitalNeed);
        Assert.NotNull(result.Scenarios[0].Irr);
        Assert.InRange(result.Scenarios[0].Irr!.Value, 0.1306m, 0.1308m);
    }

    [Fact]
    public void Calculates_Irr_When_Zero_Cash_Flow_Periods_Are_Between_Sign_Changes()
    {
        var result = _service.Evaluate([new("BASE", 1m, [-100m, 0m, 150m])], 0m);
        Assert.NotNull(result.Scenarios[0].Irr);
        Assert.InRange(result.Scenarios[0].Irr!.Value, 0.2247m, 0.2248m);
    }

    [Fact]
    public void Computes_Expected_Npv_Probability_Of_Loss_And_Expected_Loss()
    {
        var result = _service.Evaluate(
        [
            new("BASE", 0.7m, [-100m, 150m]),
            new("STRESS", 0.3m, [-100m, 50m])
        ], 0m);

        Assert.Equal(20m, result.ExpectedNpv);
        Assert.Equal(0.3m, result.ProbabilityOfLoss);
        Assert.Equal(15m, result.ExpectedLoss);
    }

    [Fact]
    public void Cvar_Uses_Weighted_Tail_And_Fractional_Boundary_Observation()
    {
        var result = _service.Evaluate(
        [
            new("GOOD", 0.8m, [-100m, 200m]),
            new("MID", 0.15m, [-100m, 80m]),
            new("BAD", 0.05m, [-100m, 0m])
        ], 0m, 0.9m);

        Assert.Equal(60m, result.CvarLoss);
    }

    [Fact]
    public void Opening_Cash_Reduces_Peak_Deficit_But_Not_Project_Npv()
    {
        var withoutCash = _service.Evaluate([new("BASE", 1m, [-100m, 50m])], 0m);
        var withCash = _service.Evaluate([new("BASE", 1m, [-100m, 50m])], 0m, openingAvailableCash: 75m);

        Assert.Equal(withoutCash.ExpectedNpv, withCash.ExpectedNpv);
        Assert.Equal(100m, withoutCash.Scenarios[0].PeakCashDeficit);
        Assert.Equal(25m, withCash.Scenarios[0].PeakCashDeficit);
    }

    [Fact]
    public void Does_Not_Produce_A_Single_Irr_For_Nonconventional_Cash_Flows()
    {
        var result = _service.Evaluate([new("BASE", 1m, [-100m, 230m, -132m])], 0m);
        Assert.Null(result.Scenarios[0].Irr);
    }

    [Fact]
    public void Rejects_Probabilities_That_Do_Not_Sum_To_One()
    {
        Assert.Throws<ArgumentException>(() => _service.Evaluate(
            [new("A", 0.6m, [-10m, 20m]), new("B", 0.6m, [-10m, 20m])], 0m));
    }

    [Fact]
    public void Rejects_Different_Period_Calendars()
    {
        Assert.Throws<ArgumentException>(() => _service.Evaluate(
            [new("A", 0.5m, [-10m, 20m]), new("B", 0.5m, [-10m, 20m, 5m])], 0m));
    }
}
