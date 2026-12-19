using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomCashFlowServiceTests
{
    private readonly UmiMomCashFlowService _service = new();

    [Fact]
    public void Computes_Period_Npv_Cumulative_Cash_And_Peak_Deficit()
    {
        var result = _service.Evaluate(new[]
        {
            new UmiMomCashFlowService.PeriodInput(1, 0m, 0m, 100m, 0.10m),
            new UmiMomCashFlowService.PeriodInput(2, 80m, 20m, 0m, 0.10m),
            new UmiMomCashFlowService.PeriodInput(3, 100m, 0m, 0m, 0.10m)
        });
        Assert.Equal(-100m, result.Periods[0].ClosingCash);
        Assert.Equal(0m, result.Periods[1].ClosingCash);
        Assert.Equal(100m, result.Periods[2].ClosingCash);
        Assert.Equal(100m, result.PeakCashDeficit);
        Assert.Equal(100m, result.WorkingCapitalNeed);
        Assert.Equal(66.8670m, result.NetPresentValue);
    }

    [Fact]
    public void Allows_Negative_Npv_When_Cash_Outflows_Exceed_Inflows()
    {
        var result = _service.Evaluate(new[] { new UmiMomCashFlowService.PeriodInput(1, 0m, 0m, 100m, 0m) });
        Assert.Equal(-100m, result.NetPresentValue);
    }

    [Fact]
    public void Rejects_Gaps_In_Period_Numbering()
    {
        Assert.Throws<ArgumentException>(() => _service.Evaluate(new[]
        {
            new UmiMomCashFlowService.PeriodInput(1, 10m, 0m, 0m, 0m),
            new UmiMomCashFlowService.PeriodInput(3, 10m, 0m, 0m, 0m)
        }));
    }

    [Fact]
    public void Rejects_Discount_Rate_At_Or_Below_Minus_One()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Evaluate(new[]
        {
            new UmiMomCashFlowService.PeriodInput(1, 10m, 0m, 0m, -1m)
        }));
    }
}
