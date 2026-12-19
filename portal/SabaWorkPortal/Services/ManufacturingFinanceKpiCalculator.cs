namespace SabaWorkPortal.Services;

public sealed record ManufacturingKpiInputs(
    int OrderCount,
    decimal PlannedQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal InputQuantity,
    decimal LaborMinutes,
    decimal MachineMinutes,
    decimal DowntimeMinutes,
    decimal EnergyKwh);

public sealed record ManufacturingKpiResult(
    int OrderCount,
    decimal PlannedQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal? PlanAttainmentPercent,
    decimal? FirstPassYieldPercent,
    decimal? ScrapRatePercent,
    decimal? ReworkRatePercent,
    decimal? DowntimeRatePercent,
    decimal? LaborMinutesPerGoodUnit,
    decimal? MachineMinutesPerGoodUnit,
    decimal? EnergyKwhPerGoodUnit);

public static class ManufacturingFinanceKpiCalculator
{
    public static ManufacturingKpiResult Calculate(ManufacturingKpiInputs x)
    {
        static decimal? Rate(decimal numerator, decimal denominator)
            => denominator > 0m ? numerator / denominator * 100m : null;
        static decimal? PerUnit(decimal numerator, decimal denominator)
            => denominator > 0m ? numerator / denominator : null;

        var completedQuantity = x.GoodQuantity + x.ScrapQuantity;
        var totalDisposition = completedQuantity + x.ReworkQuantity;
        return new ManufacturingKpiResult(
            x.OrderCount,
            x.PlannedQuantity,
            x.GoodQuantity,
            x.ScrapQuantity,
            x.ReworkQuantity,
            Rate(x.GoodQuantity, x.PlannedQuantity),
            Rate(x.GoodQuantity, completedQuantity),
            Rate(x.ScrapQuantity, completedQuantity),
            Rate(x.ReworkQuantity, totalDisposition),
            Rate(x.DowntimeMinutes, x.MachineMinutes + x.DowntimeMinutes),
            PerUnit(x.LaborMinutes, x.GoodQuantity),
            PerUnit(x.MachineMinutes, x.GoodQuantity),
            PerUnit(x.EnergyKwh, x.GoodQuantity));
    }
}
