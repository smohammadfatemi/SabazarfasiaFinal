using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record InventoryValuationTransferReversalPlan(
    long OriginalTransferLineId,
    long OriginalDestinationMovementId,
    long OriginalSourceMovementId,
    long SourceValuationLayerId,
    long DestinationValuationLayerId,
    decimal Quantity,
    decimal UnitCost,
    decimal ExtendedCost,
    string CurrencyCode);

public static class InventoryValuationTransferReversalPlanner
{
    public static InventoryValuationTransferReversalPlan Plan(
        InventoryValuationTransferLine original,
        decimal previouslyReversedQuantity,
        decimal destinationLayerRemainingQuantity,
        decimal requestedQuantity,
        bool idempotencyKeyAlreadyUsed)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (string.IsNullOrWhiteSpace(original.TransferReference) ||
            original.Id <= 0 || original.DestinationMovementId <= 0 ||
            original.SourceMovementId <= 0 ||
            original.SourceValuationLayerId <= 0 ||
            original.DestinationValuationLayerId <= 0)
            throw new InvalidOperationException("Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø§Ù†ØªÙ‚Ø§Ù„ Ø§ØµÙ„ÛŒ Ø¨Ø±Ø§ÛŒ Ø¨Ø±Ú¯Ø´Øª Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

        if (idempotencyKeyAlreadyUsed)
            throw new InvalidOperationException("Ø§ÛŒÙ† Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø¨Ø±Ú¯Ø´Øª Ù‚Ø¨Ù„Ø§Ù‹ Ø«Ø¨Øª Ø´Ø¯Ù‡ Ø§Ø³Øª.");

        if (requestedQuantity <= 0m || requestedQuantity != decimal.Round(requestedQuantity, 6))
            throw new InvalidOperationException("Ù…Ù‚Ø¯Ø§Ø± Ø¨Ø±Ú¯Ø´Øª Ø¨Ø§ÛŒØ¯ Ù…Ø«Ø¨Øª Ùˆ Ø­Ø¯Ø§Ú©Ø«Ø± Ø¨Ø§ Ø´Ø´ Ø±Ù‚Ù… Ø§Ø¹Ø´Ø§Ø± Ø¨Ø§Ø´Ø¯.");

        if (previouslyReversedQuantity < 0m ||
            previouslyReversedQuantity > original.Quantity)
            throw new InvalidOperationException("Ø³ÙˆØ§Ø¨Ù‚ Ø¨Ø±Ú¯Ø´Øª Ø§Ù†ØªÙ‚Ø§Ù„ Ø¨Ø§ Ù…Ù‚Ø¯Ø§Ø± Ø§Ù†ØªÙ‚Ø§Ù„ Ø§ØµÙ„ÛŒ Ø³Ø§Ø²Ú¯Ø§Ø± Ù†ÛŒØ³Øª.");

        var reversible = original.Quantity - previouslyReversedQuantity;
        if (requestedQuantity > reversible)
            throw new InvalidOperationException("Ù…Ù‚Ø¯Ø§Ø± Ø¨Ø±Ú¯Ø´Øª Ø§Ø² Ù…Ø§Ù†Ø¯Ù‡ Ù‚Ø§Ø¨Ù„ Ø¨Ø±Ú¯Ø´Øª Ø§Ù†ØªÙ‚Ø§Ù„ Ø¨ÛŒØ´ØªØ± Ø§Ø³Øª.");

        if (requestedQuantity > destinationLayerRemainingQuantity)
            throw new InvalidOperationException("Ù…ÙˆØ¬ÙˆØ¯ÛŒ Ù„Ø§ÛŒÙ‡ Ù…Ù‚ØµØ¯ Ø¨Ø±Ø§ÛŒ Ø¨Ø±Ú¯Ø´Øª Ú©Ø§ÙÛŒ Ù†ÛŒØ³ØªØ› Ø¨Ø®Ø´ÛŒ Ø§Ø² Ú©Ø§Ù„Ø§ Ù‚Ø¨Ù„Ø§Ù‹ Ù…ØµØ±Ù ÛŒØ§ Ù…Ù†ØªÙ‚Ù„ Ø´Ø¯Ù‡ Ø§Ø³Øª.");

        if (original.UnitCostSnapshot < 0m || string.IsNullOrWhiteSpace(original.CurrencyCode))
            throw new InvalidOperationException("Ø¨Ù‡Ø§ÛŒ ØªÙ…Ø§Ù…â€ŒØ´Ø¯Ù‡ ÛŒØ§ Ø§Ø±Ø² Ø§Ù†ØªÙ‚Ø§Ù„ Ø§ØµÙ„ÛŒ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

        return new InventoryValuationTransferReversalPlan(
            original.Id,
            original.DestinationMovementId,
            original.SourceMovementId,
            original.DestinationValuationLayerId,
            original.SourceValuationLayerId,
            requestedQuantity,
            original.UnitCostSnapshot,
            decimal.Round(requestedQuantity * original.UnitCostSnapshot, 2, MidpointRounding.AwayFromZero),
            original.CurrencyCode.Trim().ToUpperInvariant());
    }
}
