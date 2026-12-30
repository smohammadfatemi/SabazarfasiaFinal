using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

/// <summary>Immutable cost provenance for a received inventory quantity.</summary>
public sealed class InventoryValuationLayer
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int InventoryItemId { get; set; }
    public long InventoryLotId { get; set; }
    public int WarehouseLocationId { get; set; }
    public long SourceMovementId { get; set; }
    [Precision(18, 6)] public decimal OriginalQuantity { get; set; }
    [Precision(18, 6)] public decimal RemainingQuantity { get; set; }
    [Precision(18, 6)] public decimal UnitCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public InventoryValuationMethod ValuationMethod { get; set; } = InventoryValuationMethod.ActualLotCost;
    public DateTime EffectiveAtUtc { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Immutable allocation of a cost layer to one physical inventory movement.</summary>
public sealed class InventoryValuationAllocation
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long InventoryValuationLayerId { get; set; }
    public long InventoryMovementId { get; set; }
    public long? ProductionMaterialIssueId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal UnitCostSnapshot { get; set; }
    [Precision(18, 2)] public decimal ExtendedCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public InventoryValuationMethod ValuationMethod { get; set; }
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
}

/// <summary>
/// One immutable line linking the source issue, destination receipt, consumed source layer
/// and created destination layer for a single lot/cost slice.
/// </summary>
public sealed class InventoryValuationTransferLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(80)] public string TransferReference { get; set; } = "";
    public long SourceMovementId { get; set; }
    public long DestinationMovementId { get; set; }
    public long SourceValuationLayerId { get; set; }
    public long DestinationValuationLayerId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal UnitCostSnapshot { get; set; }
    [Precision(18, 2)] public decimal ExtendedCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
}

/// <summary>Immutable partial or full reversal slice for an original valuation transfer line.</summary>
public sealed class InventoryValuationTransferReversal
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long OriginalTransferLineId { get; set; }
    [Required, MaxLength(80)] public string IdempotencyKey { get; set; } = "";
    [Required, MaxLength(80)] public string ReversalReference { get; set; } = "";
    public long SourceMovementId { get; set; }
    public long DestinationMovementId { get; set; }
    public long SourceValuationLayerId { get; set; }
    public long DestinationValuationLayerId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal UnitCostSnapshot { get; set; }
    [Precision(18, 2)] public decimal ExtendedCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
}
