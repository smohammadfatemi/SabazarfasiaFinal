using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryValuationCalculatorTests
{
    private static readonly DateTime BaseDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static InventoryCostLayer[] Layers() =>
    [
        new(1, 10m, 100m, "IRR", BaseDate, null),
        new(2, 20m, 160m, "IRR", BaseDate.AddDays(2), null)
    ];

    [Fact]
    public void Fifo_ConsumesOldestCostLayersFirst()
    {
        var result = InventoryValuationCalculator.Calculate(Layers(), 15m, InventoryValuationMethod.FIFO, 2);
        Assert.Equal(1800m, result.ExtendedCost);
        Assert.Equal(120m, result.UnitCost);
        Assert.Equal("IRR", result.CurrencyCode);
        Assert.Collection(result.Allocations, _ => { }, _ => { });
        Assert.Equal(10m, result.Allocations[0].Quantity);
        Assert.Equal(5m, result.Allocations[1].Quantity);
    }

    [Fact]
    public void Lifo_ConsumesNewestCostLayersFirst()
    {
        var result = InventoryValuationCalculator.Calculate(Layers(), 15m, InventoryValuationMethod.LIFO, 1);
        Assert.Equal(2400m, result.ExtendedCost);
        Assert.Equal(160m, result.UnitCost);
        Assert.Single(result.Allocations);
    }

    [Fact]
    public void MovingWeightedAverage_UsesAvailableQuantityWeights()
    {
        var result = InventoryValuationCalculator.Calculate(Layers(), 15m, InventoryValuationMethod.MovingWeightedAverage, 1);
        Assert.Equal(2100m, result.ExtendedCost);
        Assert.Equal(140m, result.UnitCost);
        Assert.Equal(2100m, result.Allocations.Sum(x => x.ExtendedCost));
    }

    [Fact]
    public void SpecificIdentification_UsesSelectedLotCostOnly()
    {
        var result = InventoryValuationCalculator.Calculate(Layers(), 5m, InventoryValuationMethod.SpecificIdentification, 2);
        Assert.Equal(800m, result.ExtendedCost);
        Assert.Equal(160m, result.UnitCost);
    }

    [Fact]
    public void AnyValuation_RejectsZeroCostLayersToPreventUnderstatedProductionCost()
    {
        var layers = Layers();
        layers[0] = layers[0] with { UnitCost = 0m };
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationCalculator.Calculate(layers, 5m, InventoryValuationMethod.FIFO, 1));
    }

    [Fact]
    public void WeightedAverage_RejectsMixedCurrenciesWithoutExchangeRates()
    {
        var layers = Layers();
        layers[1] = layers[1] with { CurrencyCode = "USD" };
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationCalculator.Calculate(layers, 5m, InventoryValuationMethod.MovingWeightedAverage, 1));
    }
}
