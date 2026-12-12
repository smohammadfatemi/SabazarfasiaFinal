using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ManufacturingBomStatus { Draft = 1, Approved = 2, Retired = 3 }
public enum ProductionOrderStatus { Planned = 1, Released = 2, InProgress = 3, QualityHold = 4, Completed = 5, Cancelled = 6 }
public enum ProductionCostCategory { Material = 1, Labor = 2, Machine = 3, Energy = 4, Quality = 5, Overhead = 6, Freight = 7, Other = 8 }
public enum CorrectiveActionStatus { Open = 1, InProgress = 2, PendingEffectiveness = 3, Effective = 4, Ineffective = 5, Closed = 6 }

public sealed class ManufacturingBom
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int ProductItemId { get; set; }
    [Required, MaxLength(40)] public string Version { get; set; } = "1";
    [Precision(18, 6)] public decimal OutputQuantity { get; set; } = 1m;
    public ManufacturingBomStatus Status { get; set; } = ManufacturingBomStatus.Draft;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ManufacturingBomLine> Lines { get; set; } = new List<ManufacturingBomLine>();
}

public sealed class ManufacturingBomLine
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int BomId { get; set; }
    public int ComponentItemId { get; set; }
    [Precision(18, 6)] public decimal QuantityPerOutput { get; set; }
    [Precision(9, 4)] public decimal ScrapAllowancePercent { get; set; }
    public int Sequence { get; set; }
    [MaxLength(300)] public string? Notes { get; set; }
}

public sealed class ProductionOrder
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(48)] public string OrderNumber { get; set; } = "";
    public int BomId { get; set; }
    public long? PlanningRunId { get; set; }
    public long? PlanningLineId { get; set; }
    public int ProductItemId { get; set; }
    [Precision(18, 6)] public decimal PlannedQuantity { get; set; }
    [Precision(18, 6)] public decimal GoodQuantity { get; set; }
    [Precision(18, 6)] public decimal ScrapQuantity { get; set; }
    [Precision(18, 6)] public decimal ReworkQuantity { get; set; }
    public ProductionOrderStatus Status { get; set; } = ProductionOrderStatus.Planned;
    public DateTime PlannedStartUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProductionMaterialIssue
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    public int ComponentItemId { get; set; }
    public long InventoryLotId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal UnitCostSnapshot { get; set; }
    [Precision(18, 2)] public decimal ExtendedCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public InventoryValuationMethod ValuationMethod { get; set; } = InventoryValuationMethod.ActualLotCost;
    public string ValuationLayerDetailsJson { get; set; } = "[]";
    [Required, MaxLength(450)] public string IssuedByUserId { get; set; } = "";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(80)] public string? ReferenceNumber { get; set; }
}

public sealed class ProductionOperationEntry
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    [Required, MaxLength(40)] public string OperationCode { get; set; } = "";
    [Required, MaxLength(120)] public string OperationName { get; set; } = "";
    public int Sequence { get; set; }
    [Precision(12, 2)] public decimal PlannedMinutes { get; set; }
    [Precision(12, 2)] public decimal ActualMinutes { get; set; }
    [Precision(12, 2)] public decimal LaborMinutes { get; set; }
    [Precision(12, 2)] public decimal MachineMinutes { get; set; }
    [Precision(12, 2)] public decimal DowntimeMinutes { get; set; }
    [Precision(18, 4)] public decimal EnergyKwh { get; set; }
    [Precision(18, 6)] public decimal InputQuantity { get; set; }
    [Precision(18, 6)] public decimal GoodQuantity { get; set; }
    [Precision(18, 6)] public decimal ScrapQuantity { get; set; }
    [Precision(18, 6)] public decimal ReworkQuantity { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class ProductionOutput
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    public long FinishedLotId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    public DateTime ProducedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
}

public sealed class ProductionCostEntry
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    public ProductionCostCategory Category { get; set; }
    [Precision(18, 2)] public decimal Amount { get; set; }
    [Precision(18, 6)] public decimal? QuantitySnapshot { get; set; }
    [Precision(18, 6)] public decimal? UnitRateSnapshot { get; set; }
    public int? CostRateId { get; set; }
    public long? SourceOperationEntryId { get; set; }
    public long? SourceMaintenanceLaborEntryId { get; set; }
    public long? SourceMaintenanceDowntimeEventId { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Required, MaxLength(300)] public string Description { get; set; } = "";
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ManufacturingCorrectiveAction
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long? ProductionOrderId { get; set; }
    public long? SourceLotId { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(2000)] public string RootCause { get; set; } = "";
    [Required, MaxLength(2000)] public string CorrectiveAction { get; set; } = "";
    [Required, MaxLength(450)] public string OwnerUserId { get; set; } = "";
    public DateTime DueAtUtc { get; set; }
    public CorrectiveActionStatus Status { get; set; } = CorrectiveActionStatus.Open;
    [MaxLength(2000)] public string? EffectivenessEvidence { get; set; }
    [Precision(5, 2)] public decimal? EffectivenessScore { get; set; }
    public DateTime? EffectivenessVerifiedAtUtc { get; set; }
    [MaxLength(450)] public string? VerifiedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum InventoryValuationMethod { FIFO = 1, LIFO = 2, MovingWeightedAverage = 3, SpecificIdentification = 4, ActualLotCost = 5 }
public enum InventoryReportingFramework { IFRS = 1, USGAAP = 2, LocalGAAP = 3, ManagementOnly = 4 }
public enum InventoryPickingMethod { FIFO = 1, FEFO = 2, Manual = 3 }

public enum ManufacturingCostRateType { DirectLaborPerMinute = 1, MachinePerMinute = 2, EnergyPerKwh = 3, DowntimePerMinute = 4, OverheadPercent = 5 }

public sealed class ManufacturingCostRate
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public ManufacturingCostRateType RateType { get; set; }
    [Precision(18, 6)] public decimal UnitRate { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CompanyCostingPolicy
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public InventoryValuationMethod ValuationMethod { get; set; } = InventoryValuationMethod.ActualLotCost;
    public InventoryReportingFramework ReportingFramework { get; set; } = InventoryReportingFramework.LocalGAAP;
    public InventoryPickingMethod PhysicalPickingMethod { get; set; } = InventoryPickingMethod.Manual;
    public bool ManagementOnly { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string ApprovedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
