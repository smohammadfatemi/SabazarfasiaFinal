using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryValuationLayerAllocatorTests
{
    private static InventoryValuationLayer Layer(long id, decimal quantity, decimal cost, int day) => new()
    {
        Id = id, CompanyId = 1, InventoryItemId = 2, InventoryLotId = 3, WarehouseLocationId = 4,
        SourceMovementId = id + 100, OriginalQuantity = quantity, RemainingQuantity = quantity,
        UnitCost = cost, CurrencyCode = "IRR", EffectiveAtUtc = new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void Fifo_ConsumesOldestLayerFirst()
    {
        var layers = new[] { Layer(1, 4m, 10m, 1), Layer(2, 5m, 20m, 2) };
        var result = InventoryValuationLayerAllocator.Allocate(layers, 6m, InventoryValuationMethod.FIFO);
        Assert.Equal(new long[] { 1, 2 }, result.Select(x => x.LayerId));
        Assert.Equal(new decimal[] { 4m, 2m }, result.Select(x => x.Quantity));
        Assert.Equal(80m, result.Sum(x => x.ExtendedCost));
    }

    [Fact]
    public void Lifo_ConsumesNewestLayerFirst()
    {
        var layers = new[] { Layer(1, 4m, 10m, 1), Layer(2, 5m, 20m, 2) };
        var result = InventoryValuationLayerAllocator.Allocate(layers, 3m, InventoryValuationMethod.LIFO);
        Assert.Single(result);
        Assert.Equal(2, result[0].LayerId);
        Assert.Equal(3m, result[0].Quantity);
    }

    [Fact]
    public void ActualLotCost_RejectsAmbiguousMultipleLayers()
    {
        var layers = new[] { Layer(1, 2m, 10m, 1), Layer(2, 2m, 20m, 2) };
        Assert.Throws<InvalidOperationException>(() => InventoryValuationLayerAllocator.Allocate(layers, 1m, InventoryValuationMethod.ActualLotCost));
    }

    [Fact]
    public void MovingAverage_IsBlockedUntilAveragingScopeIsApproved()
    {
        var layers = new[] { Layer(1, 2m, 10m, 1), Layer(2, 6m, 20m, 2) };
        Assert.Throws<InvalidOperationException>(() => InventoryValuationLayerAllocator.Allocate(layers, 4m, InventoryValuationMethod.MovingWeightedAverage));
    }

    [Fact]
    public void Allocator_RejectsInsufficientLayerBalance()
    {
        Assert.Throws<InvalidOperationException>(() => InventoryValuationLayerAllocator.Allocate(new[] { Layer(1, 1m, 10m, 1) }, 2m, InventoryValuationMethod.FIFO));
    }

    [Fact]
    public void Allocate_RejectsMixedCurrencyLayersBeforeCombiningCosts()
    {
        var first = Layer(1, 4m, 10m, 1);
        var second = Layer(2, 5m, 20m, 2);
        second.CurrencyCode = "USD";

        var exception = Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationLayerAllocator.Allocate(new[] { first, second }, 2m, InventoryValuationMethod.FIFO));

        Assert.Contains("چندارزی", exception.Message);
    }
}
