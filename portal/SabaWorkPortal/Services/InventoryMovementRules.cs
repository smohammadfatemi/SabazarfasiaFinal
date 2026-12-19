using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class InventoryMovementRules
{
    public static bool IsOutbound(InventoryMovementType type) => type switch
    {
        InventoryMovementType.Issue or InventoryMovementType.AdjustmentDecrease => true,
        InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease => false,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public static decimal SignedQuantity(InventoryMovementType type, decimal quantity)
    {
        if (quantity <= 0m)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Inventory movement quantity must be positive.");

        return IsOutbound(type) ? -quantity : quantity;
    }
}