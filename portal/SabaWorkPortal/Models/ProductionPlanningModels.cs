using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ProductionDemandSource { SalesOrder = 1, Forecast = 2, Manual = 3 }
public enum ProductionDemandStatus { Open = 1, Planned = 2, PartiallyPlanned = 3, Cancelled = 4 }
public enum ProductionPlanningRunStatus { Draft = 1, Calculated = 2, Approved = 3, Released = 4, Cancelled = 5 }

public sealed class ProductionDemand
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(48)] public string DemandNumber { get; set; } = "";
    public int ProductItemId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal PlannedQuantity { get; set; }
    public DateTime DueAtUtc { get; set; }
    public int Priority { get; set; } = 3;
    public ProductionDemandSource Source { get; set; } = ProductionDemandSource.Manual;
    [MaxLength(100)] public string? SourceReference { get; set; }
    public ProductionDemandStatus Status { get; set; } = ProductionDemandStatus.Open;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProductionPlanningRun
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(48)] public string RunNumber { get; set; } = "";
    public DateTime HorizonStartUtc { get; set; }
    public DateTime HorizonEndUtc { get; set; }
    public ProductionPlanningRunStatus Status { get; set; } = ProductionPlanningRunStatus.Draft;
    public int DemandCount { get; set; }
    [Precision(18, 6)] public decimal TotalDemandQuantity { get; set; }
    [Precision(18, 6)] public decimal PlannedQuantity { get; set; }
    [Precision(18, 6)] public decimal MaterialShortageQuantity { get; set; }
    [Precision(18, 2)] public decimal CapacityOverloadMinutes { get; set; }
    public int UnscheduledOperationCount { get; set; }
    public int MissingRoutingCount { get; set; }
    [MaxLength(2000)] public string? CalculationNotes { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CalculatedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

public sealed class ProductionPlanningLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long PlanningRunId { get; set; }
    public long DemandId { get; set; }
    public int ProductItemId { get; set; }
    public int BomId { get; set; }
    [Precision(18, 6)] public decimal DemandQuantity { get; set; }
    [Precision(18, 6)] public decimal PlannedQuantity { get; set; }
    [Precision(18, 6)] public decimal AvailableFinishedQuantity { get; set; }
    [Precision(18, 6)] public decimal UnplannedQuantity { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime PlannedStartUtc { get; set; }
    public DateTime PlannedFinishUtc { get; set; }
    public int Priority { get; set; }
}

public sealed class ProductionMaterialRequirement
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long PlanningRunId { get; set; }
    public long PlanningLineId { get; set; }
    public int ParentProductItemId { get; set; }
    public int ComponentItemId { get; set; }
    public int BomId { get; set; }
    public int Level { get; set; }
    [Precision(18, 6)] public decimal GrossRequirement { get; set; }
    [Precision(18, 6)] public decimal AvailableQuantity { get; set; }
    [Precision(18, 6)] public decimal NetRequirement { get; set; }
    [Precision(18, 6)] public decimal ScrapAllowanceQuantity { get; set; }
    public DateTime RequiredAtUtc { get; set; }
}

public sealed class ProductionWorkCenter
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? MaintenanceAssetId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Location { get; set; }
    [Precision(8, 2)] public decimal MinutesPerShift { get; set; } = 480m;
    public int ShiftsPerDay { get; set; } = 1;
    public int WorkingDaysPerWeek { get; set; } = 6;
    public bool IsBottleneck { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProductionRoutingOperation
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int ProductItemId { get; set; }
    public int WorkCenterId { get; set; }
    [Required, MaxLength(32)] public string OperationCode { get; set; } = "";
    [Required, MaxLength(120)] public string OperationName { get; set; } = "";
    public int Sequence { get; set; }
    [Precision(12, 2)] public decimal SetupMinutes { get; set; }
    [Precision(12, 4)] public decimal RunMinutesPerUnit { get; set; }
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveToUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ProductionCapacityLoad
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long PlanningRunId { get; set; }
    public long PlanningLineId { get; set; }
    public int WorkCenterId { get; set; }
    public DateTime WorkDateUtc { get; set; }
    [Precision(12, 2)] public decimal RequiredMinutes { get; set; }
    [Precision(12, 2)] public decimal AvailableMinutes { get; set; }
    [Precision(12, 2)] public decimal OverloadMinutes { get; set; }
}
