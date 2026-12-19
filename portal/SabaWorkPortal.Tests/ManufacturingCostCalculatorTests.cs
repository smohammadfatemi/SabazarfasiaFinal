using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ManufacturingCostCalculatorTests
{
    private static readonly ManufacturingCostRate[] Rates =
    [
        new() { Id = 1, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 100m, CurrencyCode = "IRR" },
        new() { Id = 2, RateType = ManufacturingCostRateType.MachinePerMinute, UnitRate = 200m, CurrencyCode = "IRR" },
        new() { Id = 3, RateType = ManufacturingCostRateType.DowntimePerMinute, UnitRate = 50m, CurrencyCode = "IRR" },
        new() { Id = 4, RateType = ManufacturingCostRateType.EnergyPerKwh, UnitRate = 300m, CurrencyCode = "IRR" },
        new() { Id = 5, RateType = ManufacturingCostRateType.OverheadPercent, UnitRate = 10m, CurrencyCode = "IRR" }
    ];

    [Fact]
    public void SelectsLatestRateEffectiveAtOperationStartAndIgnoresFutureRates()
    {
        var history = new[]
        {
            new ManufacturingCostRate { Id = 1, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 10m, CurrencyCode = "IRR", EffectiveFromUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new ManufacturingCostRate { Id = 2, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 15m, CurrencyCode = "IRR", EffectiveFromUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc) },
            new ManufacturingCostRate { Id = 3, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 20m, CurrencyCode = "IRR", EffectiveFromUtc = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new ManufacturingCostRate { Id = 4, RateType = ManufacturingCostRateType.MachinePerMinute, UnitRate = 25m, CurrencyCode = "IRR", EffectiveFromUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc) }
        };

        var selected = ManufacturingCostCalculator.SelectEffectiveRates(
            history, new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new[] { 2, 4 }, selected.Select(x => x.Id).OrderBy(x => x));
    }

    [Fact]
    public void SelectEffectiveRatesRejectsDuplicateLatestEffectiveDates()
    {
        var date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var history = new[]
        {
            new ManufacturingCostRate { Id = 1, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 10m, CurrencyCode = "IRR", EffectiveFromUtc = date },
            new ManufacturingCostRate { Id = 2, RateType = ManufacturingCostRateType.DirectLaborPerMinute, UnitRate = 11m, CurrencyCode = "IRR", EffectiveFromUtc = date }
        };

        Assert.Throws<InvalidOperationException>(() =>
            ManufacturingCostCalculator.SelectEffectiveRates(history, date));
    }
    [Fact]
    public void CalculatesLaborMachineDowntimeEnergyAndOverheadWithRateSnapshots()
    {
        var result = ManufacturingCostCalculator.Calculate(
            new ManufacturingOperationCostInput(60m, 30m, 10m, 5m), Rates, "CUT", "برش");

        Assert.Equal(5, result.Count);
        Assert.Equal(6000m, result.Single(x => x.Category == ProductionCostCategory.Labor).Amount);
        Assert.Equal(6000m, result.Single(x => x.CostRateId == 2).Amount);
        Assert.Equal(500m, result.Single(x => x.CostRateId == 3).Amount);
        Assert.Equal(1500m, result.Single(x => x.Category == ProductionCostCategory.Energy).Amount);
        Assert.Equal(1400m, result.Single(x => x.Category == ProductionCostCategory.Overhead).Amount);
        Assert.All(result, x => Assert.Equal("IRR", x.CurrencyCode));
        Assert.Contains("دستمزد مستقیم", result.Single(x => x.Category == ProductionCostCategory.Labor).Description);
    }

    [Fact]
    public void RejectsMissingRateInsteadOfSilentlyUnderstatingCost()
    {
        var onlyMachine = Rates.Where(x => x.RateType == ManufacturingCostRateType.MachinePerMinute).ToArray();
        var error = Assert.Throws<InvalidOperationException>(() =>
            ManufacturingCostCalculator.Calculate(new ManufacturingOperationCostInput(10m, 5m, 0m, 0m), onlyMachine, "WELD", "جوشکاری"));
        Assert.Contains("دستمزد مستقیم", error.Message);
    }

    [Fact]
    public void RejectsMixedCurrenciesAcrossOperationRates()
    {
        var mixed = Rates.Select(x => x.RateType == ManufacturingCostRateType.EnergyPerKwh
            ? new ManufacturingCostRate { Id = x.Id, RateType = x.RateType, UnitRate = x.UnitRate, CurrencyCode = "USD" }
            : x).ToArray();

        Assert.Throws<InvalidOperationException>(() =>
            ManufacturingCostCalculator.Calculate(new ManufacturingOperationCostInput(1m, 1m, 0m, 1m), mixed, "PACK", "بسته‌بندی"));
    }

    [Fact]
    public void ReturnsNoCostWhenOperationHasNoCostDrivers()
    {
        var result = ManufacturingCostCalculator.Calculate(
            new ManufacturingOperationCostInput(0m, 0m, 0m, 0m), [], "QC", "کنترل کیفیت");
        Assert.Empty(result);
    }

    [Fact]
    public void RejectsDuplicateEffectiveRatesRatherThanChoosingAnArbitraryRate()
    {
        var duplicate = Rates.Append(new ManufacturingCostRate
        {
            Id = 6, RateType = ManufacturingCostRateType.DirectLaborPerMinute,
            UnitRate = 125m, CurrencyCode = "IRR"
        }).ToArray();

        Assert.Contains("بیش از یک نرخ", Assert.Throws<InvalidOperationException>(() =>
            ManufacturingCostCalculator.Calculate(new ManufacturingOperationCostInput(1m, 0m, 0m, 0m),
                duplicate, "CUT", "برش")).Message);
    }

    [Fact]
    public void RejectsInvalidCurrencyCode()
    {
        var invalid = Rates.Select(x => x.RateType == ManufacturingCostRateType.DirectLaborPerMinute
            ? new ManufacturingCostRate { Id = x.Id, RateType = x.RateType, UnitRate = x.UnitRate, CurrencyCode = "IR" }
            : x).ToArray();

        Assert.Throws<InvalidOperationException>(() =>
            ManufacturingCostCalculator.Calculate(new ManufacturingOperationCostInput(1m, 0m, 0m, 0m),
                invalid, "CUT", "برش"));
    }
}
