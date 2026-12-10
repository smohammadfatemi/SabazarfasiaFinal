using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum MaintenanceAssetCriticality { Low = 1, Medium = 2, High = 3, Critical = 4 }
public enum MaintenanceStrategy { Corrective = 1, Preventive = 2, Predictive = 3, ReliabilityBased = 4 }
public enum MaintenanceWorkOrderStatus { Open = 1, InProgress = 2, Completed = 3, Cancelled = 4 }

public sealed class MaintenanceAsset
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string AssetCode { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    public int? ParentAssetId { get; set; }
    [MaxLength(100)] public string? Manufacturer { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(120)] public string? SerialNumber { get; set; }
    [MaxLength(160)] public string? Location { get; set; }
    [Precision(18, 4)] public decimal? RatedCapacity { get; set; }
    [MaxLength(30)] public string? CapacityUnit { get; set; }
    public DateTime? InstalledAtUtc { get; set; }
    [MaxLength(500)] public string? ManualReference { get; set; }
    [MaxLength(500)] public string? WarrantyReference { get; set; }
    public DateTime? WarrantyEndsAtUtc { get; set; }
    public MaintenanceAssetCriticality Criticality { get; set; } = MaintenanceAssetCriticality.Medium;
    public MaintenanceStrategy Strategy { get; set; } = MaintenanceStrategy.Preventive;
    public bool IsActive { get; set; } = true;
    [MaxLength(2000)] public string? TechnicalNotes { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MaintenancePlan
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int AssetId { get; set; }
    [Required, MaxLength(160)] public string Title { get; set; } = "";
    public int IntervalDays { get; set; }
    public DateTime LastPerformedAtUtc { get; set; }
    public DateTime NextDueAtUtc { get; set; }
    [Required, MaxLength(3000)] public string Checklist { get; set; } = "";
    [MaxLength(500)] public string? RequiredSkill { get; set; }
    [MaxLength(1000)] public string? RequiredTools { get; set; }
    [MaxLength(2000)] public string? SafetyRequirements { get; set; }
    public bool IsActive { get; set; } = true;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MaintenanceWorkOrderPart
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    public int InventoryItemId { get; set; }
    public long InventoryLotId { get; set; }
    public int WarehouseLocationId { get; set; }
    public long InventoryMovementId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    [Precision(18, 6)] public decimal UnitCostSnapshot { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string IssuedByUserId { get; set; } = "";
}

public sealed class MaintenanceWorkOrder
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(48)] public string WorkOrderNumber { get; set; } = "";
    public int AssetId { get; set; }
    public int? PlanId { get; set; }
    public MaintenanceStrategy WorkType { get; set; }
    public MaintenanceWorkOrderStatus Status { get; set; } = MaintenanceWorkOrderStatus.Open;
    public DateTime ScheduledAtUtc { get; set; }
    public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [Precision(12, 2)] public decimal DowntimeMinutes { get; set; }
    [Precision(12, 2)] public decimal LaborMinutes { get; set; }
    [MaxLength(2000)] public string? FailureCause { get; set; }
    [MaxLength(160)] public string? FailureMode { get; set; }
    [MaxLength(160)] public string? FailureMechanism { get; set; }
    [MaxLength(120)] public string? RootCauseCategory { get; set; }
    [MaxLength(3000)] public string? RootCauseAnalysis { get; set; }
    [MaxLength(2000)] public string? ImmediateAction { get; set; }
    [MaxLength(2000)] public string? CorrectiveAction { get; set; }
    [MaxLength(2000)] public string? PreventiveAction { get; set; }
    [Precision(12, 2)] public decimal ProductionImpactMinutes { get; set; }
    [Precision(18, 4)] public decimal? OperatingHoursAtFailure { get; set; }
    [MaxLength(20)] public string? OperatingCounterUnit { get; set; }
    public bool IsRepeatFailure { get; set; }
    [MaxLength(2000)] public string? WorkPerformed { get; set; }
    [MaxLength(2000)] public string? SafetyNotes { get; set; }
    [Required, MaxLength(450)] public string ResponsibleUserId { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ClosedByUserId { get; set; }
}


/// <summary>Approved, company-owned definitions for maintenance reliability indicators.</summary>
public sealed class MaintenanceKpiDefinition
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    [Required, MaxLength(2000)] public string Formula { get; set; } = "";
    [Required, MaxLength(80)] public string Unit { get; set; } = "";
    [Required, MaxLength(1000)] public string CalculationBoundary { get; set; } = "";
    [Required, MaxLength(300)] public string DataSource { get; set; } = "";
    [Required, MaxLength(60)] public string Frequency { get; set; } = "";
    [Required, MaxLength(450)] public string OwnerUserId { get; set; } = "";
    [Precision(18, 4)] public decimal? TargetValue { get; set; }
    [Precision(18, 4)] public decimal? WarningThreshold { get; set; }
    public bool IsApproved { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public static class MaintenanceKpiApprovalRules
{
    public static bool CanApprove(string? creatorUserId, string? ownerUserId, string? approverUserId, bool hasApprovalRole)
        => hasApprovalRole
           && !string.IsNullOrWhiteSpace(creatorUserId)
           && !string.IsNullOrWhiteSpace(ownerUserId)
           && !string.IsNullOrWhiteSpace(approverUserId)
           && !string.Equals(creatorUserId, approverUserId, StringComparison.OrdinalIgnoreCase)
           && !string.Equals(ownerUserId, approverUserId, StringComparison.OrdinalIgnoreCase);
}
