using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record InventoryValuationTransferSlice(
    long SourceLayerId,
    long InventoryLotId,
    decimal Quantity,
    decimal UnitCost,
    string CurrencyCode,
    InventoryValuationMethod ValuationMethod);

public static class InventoryValuationTransferPlanner
{
    public static IReadOnlyList<InventoryValuationTransferSlice> Plan(
        IReadOnlyCollection<InventoryValuationLayer> sourceLayers,
        IReadOnlyDictionary<long, InventoryLotQualityStatus> lotQuality,
        int inventoryItemId,
        int sourceLocationId,
        decimal transferQuantity)
    {
        if (inventoryItemId <= 0 || sourceLocationId <= 0)
            throw new ArgumentOutOfRangeException(nameof(inventoryItemId));
        if (transferQuantity <= 0m || transferQuantity != decimal.Round(transferQuantity, 6))
            throw new ArgumentOutOfRangeException(nameof(transferQuantity));

        var candidates = sourceLayers
            .Where(x => x.InventoryItemId == inventoryItemId &&
                        x.WarehouseLocationId == sourceLocationId &&
                        x.RemainingQuantity > 0m)
            .OrderBy(x => x.EffectiveAtUtc)
            .ThenBy(x => x.Id)
            .ToArray();

        if (candidates.Length == 0)
            throw new InvalidOperationException("Ø¨Ø±Ø§ÛŒ Ø§ÛŒÙ† Ú©Ø§Ù„Ø§ Ø¯Ø± Ù…Ø­Ù„ Ù…Ø¨Ø¯Ø£ Ù„Ø§ÛŒÙ‡ Ø¨Ù‡Ø§ÛŒ Ù‚Ø§Ø¨Ù„ Ø§Ù†ØªÙ‚Ø§Ù„ ÙˆØ¬ÙˆØ¯ Ù†Ø¯Ø§Ø±Ø¯.");

        if (candidates.Any(x => !lotQuality.TryGetValue(x.InventoryLotId, out var quality) ||
                                quality != InventoryLotQualityStatus.Released))
            throw new InvalidOperationException("Ø§Ù†ØªÙ‚Ø§Ù„ ÙÙ‚Ø· Ø§Ø² Ø¨Ú†â€ŒÙ‡Ø§ÛŒ Ø¢Ø²Ø§Ø¯Ø´Ø¯Ù‡ Ø§Ø² Ú©Ù†ØªØ±Ù„ Ú©ÛŒÙÛŒØª Ù…Ø¬Ø§Ø² Ø§Ø³Øª.");

        if (candidates.Any(x => x.ValuationMethod == InventoryValuationMethod.MovingWeightedAverage))
            throw new InvalidOperationException("Ø§Ù†ØªÙ‚Ø§Ù„ Ù„Ø§ÛŒÙ‡â€ŒØ§ÛŒ Ø¨Ø±Ø§ÛŒ Ø±ÙˆØ´ Ù…ÛŒØ§Ù†Ú¯ÛŒÙ† Ù…ÙˆØ²ÙˆÙ† ØªØ§ Ø²Ù…Ø§Ù† ØªØ¹ÛŒÛŒÙ† Ø¯Ø§Ù…Ù†Ù‡ Ùˆ Ù‚ÙˆØ§Ø¹Ø¯ Ù…ÛŒØ§Ù†Ú¯ÛŒÙ†â€ŒÚ¯ÛŒØ±ÛŒ Ù…Ø¬Ø§Ø² Ù†ÛŒØ³Øª.");

        if (candidates.Any(x => x.UnitCost < 0m || string.IsNullOrWhiteSpace(x.CurrencyCode)))
            throw new InvalidOperationException("Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø¨Ù‡Ø§ÛŒ ØªÙ…Ø§Ù…â€ŒØ´Ø¯Ù‡ ÛŒØ§ Ø§Ø±Ø² ÛŒÚ©ÛŒ Ø§Ø² Ù„Ø§ÛŒÙ‡â€ŒÙ‡Ø§ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

        if (candidates.Select(x => x.CurrencyCode.Trim().ToUpperInvariant())
                .Distinct(StringComparer.Ordinal).Count() != 1)
            throw new InvalidOperationException("Ø§Ù†ØªÙ‚Ø§Ù„ Ú†Ù†Ø¯Ø§Ø±Ø²ÛŒ Ø¨Ø¯ÙˆÙ† ØªØ¨Ø¯ÛŒÙ„ Ù†Ø±Ø® Ù…ØµÙˆØ¨ Ù…Ø¬Ø§Ø² Ù†ÛŒØ³Øª.");

        if (transferQuantity > candidates.Sum(x => x.RemainingQuantity))
            throw new InvalidOperationException("Ù…Ù‚Ø¯Ø§Ø± Ø§Ù†ØªÙ‚Ø§Ù„ Ø§Ø² Ù…Ø§Ù†Ø¯Ù‡ Ù„Ø§ÛŒÙ‡â€ŒÙ‡Ø§ÛŒ Ø¨Ù‡Ø§ÛŒ Ù‚Ø§Ø¨Ù„ Ø§Ù†ØªÙ‚Ø§Ù„ Ø¨ÛŒØ´ØªØ± Ø§Ø³Øª.");

        var remaining = transferQuantity;
        var result = new List<InventoryValuationTransferSlice>();
        foreach (var layer in candidates)
        {
            var take = Math.Min(remaining, layer.RemainingQuantity);
            if (take <= 0m) continue;

            result.Add(new InventoryValuationTransferSlice(
                layer.Id, layer.InventoryLotId, take, layer.UnitCost,
                layer.CurrencyCode.Trim().ToUpperInvariant(), layer.ValuationMethod));

            remaining -= take;
            if (remaining == 0m) break;
        }

        if (remaining != 0m)
            throw new InvalidOperationException("Ø¨Ø±Ù†Ø§Ù…Ù‡ Ø§Ù†ØªÙ‚Ø§Ù„ Ø¨Ø§ Ù…Ø§Ù†Ø¯Ù‡ Ù„Ø§ÛŒÙ‡â€ŒÙ‡Ø§ ØªØ·Ø¨ÛŒÙ‚ Ù†Ø¯Ø§Ø±Ø¯.");

        return result;
    }
}
