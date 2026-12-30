using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class InventoryItem
{
    public int CompanyId { get; set; }
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string Sku { get; set; } = "";

    [Required, MaxLength(200)]
    public string Name { get; set; } = "";

    [Required, MaxLength(30)]
    public string Unit { get; set; } = "";

    public decimal ReorderPoint { get; set; }
    public decimal? MinimumStockLevel { get; set; }
    public decimal? MaximumStockLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WarehouseLocation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }

    [Required, MaxLength(32)]
    public string Code { get; set; } = "";

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Values are constrained by the existing production database to 1..4.
/// Receipt and AdjustmentIncrease add stock; Issue and AdjustmentDecrease remove stock.
/// A transfer is an atomic Issue + Receipt pair with the same reference number.
/// </summary>
public enum InventoryMovementType
{
    Receipt = 1,
    Issue = 2,
    AdjustmentIncrease = 3,
    AdjustmentDecrease = 4
}

public sealed class InventoryMovement
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int InventoryItemId { get; set; }
    public int WarehouseLocationId { get; set; }
    public long? InventoryLotId { get; set; }
    public InventoryMovementType Type { get; set; }
    public decimal Quantity { get; set; }

    [MaxLength(80)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public InventoryItem? InventoryItem { get; set; }
    public WarehouseLocation? WarehouseLocation { get; set; }
    public InventoryLot? InventoryLot { get; set; }
}