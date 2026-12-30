using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryValuationTransferReversalPlannerTests
{
    private static InventoryValuationTransferLine Transfer() => new()
    {
        Id = 20, CompanyId = 1, TransferReference = "TR-ORIGINAL",
        SourceMovementId = 101, DestinationMovementId = 102,
        SourceValuationLayerId = 201, DestinationValuationLayerId = 202,
        Quantity = 10m, UnitCostSnapshot = 125.50m,
        ExtendedCost = 1255m, CurrencyCode = "IRR"
    };

    [Fact]
    public void Plan_FullReversalSwapsMovementAndLayerDirections()
    {
        var plan = InventoryValuationTransferReversalPlanner.Plan(Transfer(), 0m, 10m, 10m, false);

        Assert.Equal(102, plan.OriginalDestinationMovementId);
        Assert.Equal(101, plan.OriginalSourceMovementId);
        Assert.Equal(202, plan.SourceValuationLayerId);
        Assert.Equal(201, plan.DestinationValuationLayerId);
        Assert.Equal(10m, plan.Quantity);
        Assert.Equal(1255m, plan.ExtendedCost);
    }

    [Fact]
    public void Plan_AllowsPartialReversalAndKeepsOriginalCost()
    {
        var plan = InventoryValuationTransferReversalPlanner.Plan(Transfer(), 2m, 8m, 3m, false);

        Assert.Equal(3m, plan.Quantity);
        Assert.Equal(125.50m, plan.UnitCost);
        Assert.Equal(376.50m, plan.ExtendedCost);
    }

    [Fact]
    public void Plan_RejectsReversalBeyondRemainingOriginalQuantity()
    {
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationTransferReversalPlanner.Plan(Transfer(), 8m, 10m, 3m, false));
    }

    [Fact]
    public void Plan_RejectsWhenDestinationLayerWasConsumed()
    {
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationTransferReversalPlanner.Plan(Transfer(), 0m, 2m, 3m, false));
    }

    [Fact]
    public void Plan_RejectsRepeatedIdempotencyKey()
    {
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationTransferReversalPlanner.Plan(Transfer(), 0m, 10m, 1m, true));
    }

    [Fact]
    public void Plan_RejectsZeroOrExcessPrecision()
    {
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationTransferReversalPlanner.Plan(Transfer(), 0m, 10m, 0m, false));
        Assert.Throws<InvalidOperationException>(() =>
            InventoryValuationTransferReversalPlanner.Plan(Transfer(), 0m, 10m, 1.0000001m, false));
    }
}
