using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ManufacturingFinanceKpiCalculatorTests
{
    [Fact]
    public void CalculatesManufacturingYieldLossEfficiencyAndResourceIntensity()
    {
        var result = ManufacturingFinanceKpiCalculator.Calculate(new ManufacturingKpiInputs(
            OrderCount: 4,
            PlannedQuantity: 1_000m,
            GoodQuantity: 800m,
            ScrapQuantity: 100m,
            ReworkQuantity: 50m,
            InputQuantity: 950m,
            LaborMinutes: 16_000m,
            MachineMinutes: 12_000m,
            DowntimeMinutes: 2_000m,
            EnergyKwh: 4_000m));

        Assert.Equal(4, result.OrderCount);
        Assert.Equal(80m, result.PlanAttainmentPercent);
        Assert.InRange(result.FirstPassYieldPercent!.Value, 88.88888888m, 88.88888889m);
        Assert.InRange(result.ScrapRatePercent!.Value, 11.11111111m, 11.11111112m);
        Assert.InRange(result.ReworkRatePercent!.Value, 5.26315789m, 5.26315790m);
        Assert.InRange(result.DowntimeRatePercent!.Value, 14.28571428m, 14.28571429m);
        Assert.Equal(20m, result.LaborMinutesPerGoodUnit);
        Assert.Equal(15m, result.MachineMinutesPerGoodUnit);
        Assert.Equal(5m, result.EnergyKwhPerGoodUnit);
    }

    [Fact]
    public void DoesNotInventRatiosWhenDenominatorsAreMissing()
    {
        var result = ManufacturingFinanceKpiCalculator.Calculate(new ManufacturingKpiInputs(
            0, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m));

        Assert.Null(result.PlanAttainmentPercent);
        Assert.Null(result.FirstPassYieldPercent);
        Assert.Null(result.ScrapRatePercent);
        Assert.Null(result.ReworkRatePercent);
        Assert.Null(result.DowntimeRatePercent);
        Assert.Null(result.LaborMinutesPerGoodUnit);
        Assert.Null(result.MachineMinutesPerGoodUnit);
        Assert.Null(result.EnergyKwhPerGoodUnit);
    }
}
