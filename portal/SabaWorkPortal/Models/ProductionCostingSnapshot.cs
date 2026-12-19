using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ProductionCostingSnapshotStatus { Calculated = 1, Approved = 2, Posted = 3, Reversed = 4 }

public sealed class ProductionCostingSnapshot
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    public int Version { get; set; }
    public ProductionCostingSnapshotStatus Status { get; set; } = ProductionCostingSnapshotStatus.Calculated;
    public InventoryValuationMethod ValuationMethod { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Precision(18, 2)] public decimal TotalCost { get; set; }
    [Precision(18, 2)] public decimal AllocatedCost { get; set; }
    [Precision(18, 2)] public decimal WorkInProcessCost { get; set; }
    [Required, MaxLength(450)] public string CalculatedByUserId { get; set; } = "";
    public DateTime CalculatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(1000)] public string? Notes { get; set; }
    public ICollection<ProductionCostingSnapshotLine> Lines { get; set; } = new List<ProductionCostingSnapshotLine>();
}

public sealed class ProductionCostingSnapshotLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long SnapshotId { get; set; }
    public long ProductionOrderId { get; set; }
    [Required, MaxLength(40)] public string SourceType { get; set; } = "";
    public long SourceId { get; set; }
    public ProductionCostCategory Category { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Precision(18, 2)] public decimal SourceAmount { get; set; }
    [Precision(18, 2)] public decimal AllocatedAmount { get; set; }
    [Precision(18, 2)] public decimal WorkInProcessAmount { get; set; }
    public long? FinishedLotId { get; set; }
    [Precision(18, 6)] public decimal OutputQuantity { get; set; }
    [Precision(18, 6)] public decimal UnitCost { get; set; }
    [Required, MaxLength(300)] public string Description { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
