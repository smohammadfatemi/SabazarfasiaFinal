using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class InventoryValuationLayerFactory
{
    public static InventoryValuationLayer FromReceipt(
        int companyId,
        int inventoryItemId,
        long inventoryLotId,
        int warehouseLocationId,
        long sourceMovementId,
        decimal quantity,
        decimal unitCost,
        string currencyCode,
        string createdByUserId,
        DateTime effectiveAtUtc)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        if (inventoryItemId <= 0) throw new ArgumentOutOfRangeException(nameof(inventoryItemId));
        if (inventoryLotId <= 0) throw new ArgumentOutOfRangeException(nameof(inventoryLotId));
        if (warehouseLocationId <= 0) throw new ArgumentOutOfRangeException(nameof(warehouseLocationId));
        if (sourceMovementId <= 0) throw new ArgumentOutOfRangeException(nameof(sourceMovementId));
        if (quantity <= 0m || quantity != decimal.Round(quantity, 6))
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitCost < 0m || unitCost != decimal.Round(unitCost, 6))
            throw new ArgumentOutOfRangeException(nameof(unitCost));
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
            throw new ArgumentException("A three-character currency code is required.", nameof(currencyCode));
        if (string.IsNullOrWhiteSpace(createdByUserId) || createdByUserId.Length > 450)
            throw new ArgumentException("A valid creating user is required.", nameof(createdByUserId));
        if (effectiveAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("The effective timestamp must be UTC.", nameof(effectiveAtUtc));

        return new InventoryValuationLayer
        {
            CompanyId = companyId,
            InventoryItemId = inventoryItemId,
            InventoryLotId = inventoryLotId,
            WarehouseLocationId = warehouseLocationId,
            SourceMovementId = sourceMovementId,
            OriginalQuantity = quantity,
            RemainingQuantity = quantity,
            UnitCost = unitCost,
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            ValuationMethod = InventoryValuationMethod.ActualLotCost,
            EffectiveAtUtc = effectiveAtUtc,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
