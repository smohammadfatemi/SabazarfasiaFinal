using Xunit;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Tests;

public sealed class ProductionMaterialReservationPlannerTests
{
    [Fact]
    public void Fifo_AllocatesOldestLotsFirstAcrossWarehouses()
    {
        var stock = new[]
        {
            new ReservationLotStock(20, 7, 1, 4m, new DateTime(2026, 1, 2), null),
            new ReservationLotStock(10, 7, 2, 3m, new DateTime(2026, 1, 1), null)
        };

        var result = ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 5m, DateTime.UtcNow) }, stock, InventoryPickingMethod.FIFO);

        Assert.True(result.IsComplete);
        Assert.Collection(result.Allocations.OrderBy(x => x.InventoryLotId),
            x => { Assert.Equal(10, x.InventoryLotId); Assert.Equal(3m, x.Quantity); },
            x => { Assert.Equal(20, x.InventoryLotId); Assert.Equal(2m, x.Quantity); });
    }

    [Fact]
    public void Fefo_AllocatesEarliestExpiryFirst()
    {
        var stock = new[]
        {
            new ReservationLotStock(10, 7, 1, 4m, new DateTime(2026, 1, 1), new DateTime(2027, 12, 31)),
            new ReservationLotStock(20, 7, 1, 4m, new DateTime(2026, 2, 1), new DateTime(2027, 6, 30))
        };

        var result = ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 3m, DateTime.UtcNow) }, stock, InventoryPickingMethod.FEFO);

        Assert.True(result.IsComplete);
        Assert.Equal(20, Assert.Single(result.Allocations).InventoryLotId);
    }

    [Fact]
    public void SharedStock_IsNotAllocatedTwiceAcrossOrders()
    {
        var stock = new[] { new ReservationLotStock(10, 7, 1, 5m, DateTime.UtcNow, null) };
        var demands = new[]
        {
            new ReservationDemand(100, 7, 4m, new DateTime(2026, 1, 1)),
            new ReservationDemand(101, 7, 3m, new DateTime(2026, 1, 2))
        };

        var result = ProductionMaterialReservationPlanner.Allocate(demands, stock, InventoryPickingMethod.FIFO);

        Assert.False(result.IsComplete);
        Assert.Equal(5m, result.Allocations.Sum(x => x.Quantity));
        Assert.Equal(2m, Assert.Single(result.Shortages).Quantity);
    }

    [Fact]
    public void ManualPicking_DoesNotSilentlyChooseLots()
    {
        var stock = new[] { new ReservationLotStock(10, 7, 1, 5m, DateTime.UtcNow, null) };
        Assert.Throws<InvalidOperationException>(() => ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 1m, DateTime.UtcNow) }, stock, InventoryPickingMethod.Manual));
    }

    [Fact]
    public void InvalidQuantities_AreRejected()
    {
        Assert.Throws<InvalidOperationException>(() => ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 0m, DateTime.UtcNow) },
            Array.Empty<ReservationLotStock>(), InventoryPickingMethod.FIFO));
    }

    [Fact]
    public void DuplicateLotLocationStock_IsRejectedInsteadOfDoubleCounted()
    {
        var stock = new[]
        {
            new ReservationLotStock(10, 7, 1, 5m, DateTime.UtcNow, null),
            new ReservationLotStock(10, 7, 1, 5m, DateTime.UtcNow, null)
        };

        Assert.Throws<InvalidOperationException>(() => ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 6m, DateTime.UtcNow) }, stock, InventoryPickingMethod.FIFO));
    }

    [Fact]
    public void InvalidIdentifiers_AreRejected()
    {
        Assert.Throws<InvalidOperationException>(() => ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(0, 7, 1m, DateTime.UtcNow) },
            Array.Empty<ReservationLotStock>(), InventoryPickingMethod.FIFO));
        Assert.Throws<InvalidOperationException>(() => ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 1m, DateTime.UtcNow) },
            new[] { new ReservationLotStock(10, 7, 0, 1m, DateTime.UtcNow, null) }, InventoryPickingMethod.FIFO));
    }

    [Fact]
    public void Fefo_NonExpiringLotsAreUsedAfterDatedLots()
    {
        var stock = new[]
        {
            new ReservationLotStock(10, 7, 1, 2m, new DateTime(2026, 1, 1), null),
            new ReservationLotStock(20, 7, 1, 2m, new DateTime(2026, 2, 1), new DateTime(2027, 1, 1))
        };

        var result = ProductionMaterialReservationPlanner.Allocate(
            new[] { new ReservationDemand(100, 7, 3m, DateTime.UtcNow) }, stock, InventoryPickingMethod.FEFO);

        Assert.True(result.IsComplete);
        Assert.Collection(result.Allocations.OrderBy(x => x.InventoryLotId),
            x => { Assert.Equal(10, x.InventoryLotId); Assert.Equal(1m, x.Quantity); },
            x => { Assert.Equal(20, x.InventoryLotId); Assert.Equal(2m, x.Quantity); });
    }
}
