namespace SabaWorkPortal.Models;

public enum InventoryMovementType
{
    Receipt = 1,
    Issue = 2,
    CountIncrease = 3,
    CountDecrease = 4
}

/// <summary>Tenant-scoped stock keeping unit. Balances are derived from immutable movements.</summary>
public sealed class InventoryItem
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "عدد";
    public decimal ReorderPoint { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Physical or logical stock location inside one company.</summary>
public sealed class WarehouseLocation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Append-only inventory ledger. On-hand quantity is calculated from movements,
/// so no user-editable balance can silently drift from the transaction history.
/// </summary>
public sealed class InventoryMovement
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int InventoryItemId { get; set; }
    public int WarehouseLocationId { get; set; }
    public InventoryMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public InventoryItem? InventoryItem { get; set; }
    public WarehouseLocation? WarehouseLocation { get; set; }
}
