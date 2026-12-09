using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record InventoryCostLayer(long LotId, decimal AvailableQuantity, decimal UnitCost, string CurrencyCode, DateTime ReceivedAtUtc, DateTime? ExpiryAtUtc);
public sealed record InventoryCostAllocation(long LotId, decimal Quantity, decimal UnitCost, decimal ExtendedCost);
public sealed record InventoryIssueCost(decimal Quantity, decimal UnitCost, decimal ExtendedCost, string CurrencyCode, IReadOnlyList<InventoryCostAllocation> Allocations);

public static class InventoryValuationCalculator
{
    public static InventoryIssueCost Calculate(
        IEnumerable<InventoryCostLayer> source,
        decimal issueQuantity,
        InventoryValuationMethod method,
        long selectedLotId)
    {
        if (issueQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(issueQuantity));
        var layers = source.Where(x => x.AvailableQuantity > 0)
            .OrderBy(x => x.ReceivedAtUtc).ToList();
        if (layers.Count == 0) throw new InvalidOperationException("No released inventory cost layers are available.");
        if (layers.Any(x => x.UnitCost <= 0 || string.IsNullOrWhiteSpace(x.CurrencyCode)))
            throw new InvalidOperationException("Inventory cost layers must have a positive, recorded unit cost and a valid currency before production issue.");
        var currencies = layers.Select(x => x.CurrencyCode.Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal).ToList();

        if (method is InventoryValuationMethod.ActualLotCost or InventoryValuationMethod.SpecificIdentification)
        {
            var selected = layers.SingleOrDefault(x => x.LotId == selectedLotId)
                ?? throw new InvalidOperationException("The selected lot has no available cost layer.");
            if (issueQuantity > selected.AvailableQuantity)
                throw new InvalidOperationException("The selected lot does not have enough available quantity.");
            var amount = decimal.Round(issueQuantity * selected.UnitCost, 2, MidpointRounding.AwayFromZero);
            return new InventoryIssueCost(issueQuantity, selected.UnitCost, amount, selected.CurrencyCode.ToUpperInvariant(), [new InventoryCostAllocation(selected.LotId, issueQuantity, selected.UnitCost, amount)]);
        }

        if (currencies.Count != 1)
            throw new InvalidOperationException("A valuation across multiple currencies requires approved exchange rates first.");

        decimal totalCost;
        List<InventoryCostAllocation> allocations = [];
        switch (method)
        {
            case InventoryValuationMethod.FIFO:
            case InventoryValuationMethod.LIFO:
                var ordered = method == InventoryValuationMethod.FIFO
                    ? layers.OrderBy(x => x.ReceivedAtUtc)
                    : layers.OrderByDescending(x => x.ReceivedAtUtc);
                var remaining = issueQuantity;
                totalCost = 0m;
                foreach (var layer in ordered)
                {
                    var take = Math.Min(remaining, layer.AvailableQuantity);
                    var layerCost = decimal.Round(take * layer.UnitCost, 2, MidpointRounding.AwayFromZero);
                    totalCost += layerCost;
                    if (take > 0) allocations.Add(new InventoryCostAllocation(layer.LotId, take, layer.UnitCost, layerCost));
                    remaining -= take;
                    if (remaining <= 0) break;
                }
                if (remaining > 0) throw new InvalidOperationException("Insufficient released stock across valuation layers.");
                break;

            case InventoryValuationMethod.MovingWeightedAverage:
                var available = layers.Sum(x => x.AvailableQuantity);
                if (issueQuantity > available) throw new InvalidOperationException("Insufficient released stock for weighted-average valuation.");
                var average = layers.Sum(x => x.AvailableQuantity * x.UnitCost) / available;
                totalCost = issueQuantity * average;
                allocations = layers.Select(x => { var allocatedQty = issueQuantity * x.AvailableQuantity / available; var allocatedCost = decimal.Round(allocatedQty * x.UnitCost, 2, MidpointRounding.AwayFromZero); return new InventoryCostAllocation(x.LotId, allocatedQty, x.UnitCost, allocatedCost); }).ToList();
                totalCost = allocations.Sum(x => x.ExtendedCost);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(method), "Unsupported inventory valuation method.");
        }

        var unitCost = decimal.Round(totalCost / issueQuantity, 6, MidpointRounding.AwayFromZero);
        return new InventoryIssueCost(issueQuantity, unitCost,
            decimal.Round(totalCost, 2, MidpointRounding.AwayFromZero), currencies[0], allocations);
    }
}
