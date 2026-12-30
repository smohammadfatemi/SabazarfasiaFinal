using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryValuationLayerFactoryTests
{
    [Fact]
    public void FromReceipt_CreatesFullyAvailableActualCostLayer()
    {
        var now = new DateTime(2026, 12, 29, 10, 30, 0, DateTimeKind.Utc);
        var layer = InventoryValuationLayerFactory.FromReceipt(7, 12, 91, 4, 250, 3.5m, 125.75m, " irr ", "user-1", now);

        Assert.Equal(7, layer.CompanyId);
        Assert.Equal(12, layer.InventoryItemId);
        Assert.Equal(91, layer.InventoryLotId);
        Assert.Equal(4, layer.WarehouseLocationId);
        Assert.Equal(250, layer.SourceMovementId);
        Assert.Equal(3.5m, layer.OriginalQuantity);
        Assert.Equal(3.5m, layer.RemainingQuantity);
        Assert.Equal(125.75m, layer.UnitCost);
        Assert.Equal("IRR", layer.CurrencyCode);
        Assert.Equal(InventoryValuationMethod.ActualLotCost, layer.ValuationMethod);
        Assert.Equal(now, layer.EffectiveAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromReceipt_RejectsNonPositiveQuantity(decimal quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InventoryValuationLayerFactory.FromReceipt(7, 12, 91, 4, 250, quantity, 10m, "IRR", "user-1", DateTime.UtcNow));
    }

    [Fact]
    public void FromReceipt_RejectsNonUtcEffectiveTimestamp()
    {
        Assert.Throws<ArgumentException>(() =>
            InventoryValuationLayerFactory.FromReceipt(7, 12, 91, 4, 250, 1m, 10m, "IRR", "user-1", DateTime.Now));
    }
}
