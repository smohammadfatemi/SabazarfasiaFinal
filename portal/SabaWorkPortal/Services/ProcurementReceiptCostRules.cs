namespace SabaWorkPortal.Services;

public static class ProcurementReceiptCostRules
{
    public static decimal CalculateInventoryUnitCost(decimal unitPrice, decimal discountAmount, decimal orderedQuantity)
    {
        if (unitPrice < 0m) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (discountAmount < 0m) throw new ArgumentOutOfRangeException(nameof(discountAmount));
        if (orderedQuantity <= 0m) throw new ArgumentOutOfRangeException(nameof(orderedQuantity));

        var netUnitCost = unitPrice - (discountAmount / orderedQuantity);
        if (netUnitCost < 0m)
            throw new InvalidOperationException("The net inventory unit cost cannot be negative.");

        return decimal.Round(netUnitCost, 6, MidpointRounding.AwayFromZero);
    }
}
