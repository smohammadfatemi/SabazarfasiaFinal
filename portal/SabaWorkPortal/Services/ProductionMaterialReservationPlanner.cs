using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class ProductionMaterialReservationPlanner
{
    public static ProductionMaterialReservationPlan Allocate(
        IReadOnlyList<ReservationDemand> demands,
        IReadOnlyList<ReservationLotStock> stock,
        InventoryPickingMethod pickingMethod)
    {
        ArgumentNullException.ThrowIfNull(demands);
        ArgumentNullException.ThrowIfNull(stock);
        if (demands.Any(x => x.ProductionOrderId <= 0 || x.ComponentItemId <= 0 || x.Quantity <= 0m))
            throw new InvalidOperationException("Reservation demands require positive order, component and quantity values.");
        if (stock.Any(x => x.InventoryLotId <= 0 || x.ComponentItemId <= 0 || x.WarehouseLocationId <= 0 || x.AvailableQuantity < 0m))
            throw new InvalidOperationException("Lot stock requires positive identifiers and non-negative availability.");
        if (stock.GroupBy(x => (x.InventoryLotId, x.WarehouseLocationId)).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A lot/location stock position must be supplied exactly once.");
        if (stock.GroupBy(x => x.InventoryLotId).Any(g => g.Select(x => x.ComponentItemId).Distinct().Count() > 1))
            throw new InvalidOperationException("An inventory lot cannot represent multiple component items.");
        if (pickingMethod == InventoryPickingMethod.Manual)
            throw new InvalidOperationException("Manual lot selection is required; automatic reservation is not permitted.");

        var remaining = stock.ToDictionary(x => (x.InventoryLotId, x.WarehouseLocationId), x => x.AvailableQuantity);
        var allocations = new List<ReservationAllocation>();
        var shortages = new List<ReservationShortage>();

        foreach (var demand in demands.OrderBy(x => x.RequiredAtUtc).ThenBy(x => x.ProductionOrderId).ThenBy(x => x.ComponentItemId))
        {
            var candidates = stock.Where(x => x.ComponentItemId == demand.ComponentItemId && remaining[(x.InventoryLotId, x.WarehouseLocationId)] > 0m);
            candidates = pickingMethod switch
            {
                InventoryPickingMethod.FIFO => candidates.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.InventoryLotId).ThenBy(x => x.WarehouseLocationId),
                InventoryPickingMethod.FEFO => candidates.OrderBy(x => x.ExpiryDateUtc ?? DateTime.MaxValue).ThenBy(x => x.ReceivedAtUtc).ThenBy(x => x.InventoryLotId).ThenBy(x => x.WarehouseLocationId),
                _ => throw new InvalidOperationException("Unsupported inventory picking method.")
            };

            var needed = demand.Quantity;
            foreach (var lot in candidates)
            {
                if (needed <= 0m) break;
                var key = (lot.InventoryLotId, lot.WarehouseLocationId);
                var quantity = Math.Min(needed, remaining[key]);
                if (quantity <= 0m) continue;
                allocations.Add(new ReservationAllocation(demand.ProductionOrderId, demand.ComponentItemId,
                    lot.InventoryLotId, lot.WarehouseLocationId, quantity));
                remaining[key] -= quantity;
                needed -= quantity;
            }

            if (needed > 0m)
                shortages.Add(new ReservationShortage(demand.ProductionOrderId, demand.ComponentItemId, needed));
        }

        return new ProductionMaterialReservationPlan(allocations, shortages);
    }
}

public sealed record ReservationDemand(long ProductionOrderId, int ComponentItemId, decimal Quantity, DateTime RequiredAtUtc);
public sealed record ReservationLotStock(long InventoryLotId, int ComponentItemId, int WarehouseLocationId,
    decimal AvailableQuantity, DateTime ReceivedAtUtc, DateTime? ExpiryDateUtc);
public sealed record ReservationAllocation(long ProductionOrderId, int ComponentItemId, long InventoryLotId,
    int WarehouseLocationId, decimal Quantity);
public sealed record ReservationShortage(long ProductionOrderId, int ComponentItemId, decimal Quantity);
public sealed record ProductionMaterialReservationPlan(IReadOnlyList<ReservationAllocation> Allocations,
    IReadOnlyList<ReservationShortage> Shortages)
{
    public bool IsComplete => Shortages.Count == 0;
}
