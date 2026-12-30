using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryValuationTransferPlannerTests
{
    private static InventoryValuationLayer Layer(long id, long lotId, int itemId, int locationId, decimal quantity, decimal cost, int day) => new()
    {
        Id = id, CompanyId = 1, InventoryItemId = itemId, InventoryLotId = lotId,
        WarehouseLocationId = locationId, SourceMovementId = id + 100,
        OriginalQuantity = quantity, RemainingQuantity = quantity, UnitCost = cost,
        CurrencyCode = "IRR", ValuationMethod = InventoryValuationMethod.FIFO,
        EffectiveAtUtc = new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void Plan_PreservesEachSourceLotAndCostLayer()
    {
        var layers = new[] { Layer(1, 101, 2, 4, 3m, 100m, 1), Layer(2, 102, 2, 4, 5m, 120m, 2) };
        var quality = new Dictionary<long, InventoryLotQualityStatus>
        {
            [101] = InventoryLotQualityStatus.Released,
            [102] = InventoryLotQualityStatus.Released
        };

        var plan = InventoryValuationTransferPlanner.Plan(layers, quality, 2, 4, 6m);

        Assert.Equal(new long[] { 1, 2 }, plan.Select(x => x.SourceLayerId));
        Assert.Equal(new long[] { 101, 102 }, plan.Select(x => x.InventoryLotId));
        Assert.Equal(new decimal[] { 3m, 3m }, plan.Select(x => x.Quantity));
        Assert.Equal(new decimal[] { 100m, 120m }, plan.Select(x => x.UnitCost));
        Assert.Equal(660m, plan.Sum(x => x.Quantity * x.UnitCost));
    }

    [Fact]
    public void Plan_RejectsQuarantinedLot()
    {
        var layers = new[] { Layer(1, 101, 2, 4, 3m, 100m, 1) };
        var quality = new Dictionary<long, InventoryLotQualityStatus> { [101] = InventoryLotQualityStatus.Quarantined };

        Assert.Throws<InvalidOperationException>(() => InventoryValuationTransferPlanner.Plan(layers, quality, 2, 4, 1m));
    }

    [Fact]
    public void Plan_RejectsMissingLotQuality()
    {
        var layers = new[] { Layer(1, 101, 2, 4, 3m, 100m, 1) };
        Assert.Throws<InvalidOperationException>(() => InventoryValuationTransferPlanner.Plan(layers, new Dictionary<long, InventoryLotQualityStatus>(), 2, 4, 1m));
    }

    [Fact]
    public void Plan_RejectsMixedCurrencyLayers()
    {
        var first = Layer(1, 101, 2, 4, 3m, 100m, 1);
        var second = Layer(2, 102, 2, 4, 5m, 120m, 2);
        second.CurrencyCode = "USD";
        var quality = new Dictionary<long, InventoryLotQualityStatus>
        {
            [101] = InventoryLotQualityStatus.Released,
            [102] = InventoryLotQualityStatus.Released
        };

        Assert.Throws<InvalidOperationException>(() => InventoryValuationTransferPlanner.Plan(new[] { first, second }, quality, 2, 4, 1m));
    }

    [Fact]
    public void Plan_RejectsInsufficientLayerBalance()
    {
        var layers = new[] { Layer(1, 101, 2, 4, 3m, 100m, 1) };
        var quality = new Dictionary<long, InventoryLotQualityStatus> { [101] = InventoryLotQualityStatus.Released };

        Assert.Throws<InvalidOperationException>(() => InventoryValuationTransferPlanner.Plan(layers, quality, 2, 4, 4m));
    }

    [Fact]
    public void Plan_IgnoresLayersFromOtherItemsAndLocations()
    {
        var layers = new[]
        {
            Layer(1, 101, 2, 4, 3m, 100m, 1),
            Layer(2, 102, 3, 4, 5m, 120m, 2),
            Layer(3, 103, 2, 9, 5m, 120m, 3)
        };
        var quality = new Dictionary<long, InventoryLotQualityStatus>
        {
            [101] = InventoryLotQualityStatus.Released,
            [102] = InventoryLotQualityStatus.Released,
            [103] = InventoryLotQualityStatus.Released
        };

        var plan = InventoryValuationTransferPlanner.Plan(layers, quality, 2, 4, 2m);
        Assert.Single(plan);
        Assert.Equal(1, plan[0].SourceLayerId);
    }
    [Fact]
    public void Plan_RejectsMovingWeightedAverageUntilPolicyIsDefined()
    {
        var layer = Layer(1, 101, 2, 4, 3m, 100m, 1);
        layer.ValuationMethod = InventoryValuationMethod.MovingWeightedAverage;
        var quality = new Dictionary<long, InventoryLotQualityStatus> { [101] = InventoryLotQualityStatus.Released };

        Assert.Throws<InvalidOperationException>(() => InventoryValuationTransferPlanner.Plan(new[] { layer }, quality, 2, 4, 1m));
    }
}
