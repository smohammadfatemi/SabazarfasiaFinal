using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum MaintenanceAssetCriticality { Low = 1, Medium = 2, High = 3, Critical = 4 }
public enum MaintenanceAssetOperationalStatus { InService = 1, UnderMaintenance = 2, AwaitingRelease = 3, OutOfService = 4 }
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
    public MaintenanceAssetOperationalStatus OperationalStatus { get; set; } = MaintenanceAssetOperationalStatus.InService;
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
    public long? ProductionOrderId { get; set; }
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



public enum MaintenanceRcaStatus { Draft = 1, Submitted = 2, Approved = 3, Rejected = 4 }
public enum MaintenanceCapaStatus { Open = 1, InProgress = 2, PendingEffectiveness = 3, Effective = 4, Ineffective = 5, Closed = 6 }

/// <summary>Versionable evidence-backed root-cause analysis linked to a maintenance work order.</summary>
public sealed class MaintenanceRootCauseAnalysis
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    [Required, MaxLength(40)] public string AnalysisNumber { get; set; } = "";
    [Required, MaxLength(160)] public string Methodology { get; set; } = "";
    [Required, MaxLength(2000)] public string ProblemStatement { get; set; } = "";
    [Required, MaxLength(3000)] public string EvidenceSummary { get; set; } = "";
    [Required, MaxLength(3000)] public string RootCause { get; set; } = "";
    [MaxLength(2000)] public string? ContributingFactors { get; set; }
    [MaxLength(2000)] public string? ContainmentAction { get; set; }
    public MaintenanceRcaStatus Status { get; set; } = MaintenanceRcaStatus.Draft;
    [Required, MaxLength(450)] public string AnalystUserId { get; set; } = "";
    [MaxLength(450)] public string? ReviewedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

/// <summary>Corrective/preventive action with ownership, due date and effectiveness evidence.</summary>
public sealed class MaintenanceCapaAction
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    public long RcaId { get; set; }
    [Required, MaxLength(40)] public string ActionNumber { get; set; } = "";
    [Required, MaxLength(20)] public string ActionType { get; set; } = "";
    [Required, MaxLength(2000)] public string ActionDescription { get; set; } = "";
    [Required, MaxLength(450)] public string OwnerUserId { get; set; } = "";
    public DateTime DueAtUtc { get; set; }
    public MaintenanceCapaStatus Status { get; set; } = MaintenanceCapaStatus.Open;
    [MaxLength(2000)] public string? CompletionEvidence { get; set; }
    [MaxLength(2000)] public string? EffectivenessCriteria { get; set; }
    [MaxLength(2000)] public string? EffectivenessEvidence { get; set; }
    [MaxLength(450)] public string? EffectivenessReviewedByUserId { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? EffectivenessReviewedAtUtc { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public enum MaintenanceReturnToServiceStatus { Draft = 1, Submitted = 2, Approved = 3, Rejected = 4 }

/// <summary>Independent safety and functional release gate after maintenance work is completed.</summary>
public sealed class MaintenanceReturnToService
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    [Required, MaxLength(40)] public string ReleaseNumber { get; set; } = "";
    [Required, MaxLength(2000)] public string InspectionResult { get; set; } = "";
    [Required, MaxLength(2000)] public string SafetyVerification { get; set; } = "";
    [Required, MaxLength(2000)] public string FunctionalTestResult { get; set; } = "";
    [MaxLength(2000)] public string? ProductionAcceptance { get; set; }
    [MaxLength(2000)] public string? RestrictionsOrConditions { get; set; }
    public MaintenanceReturnToServiceStatus Status { get; set; } = MaintenanceReturnToServiceStatus.Draft;
    [Required, MaxLength(450)] public string RequestedByUserId { get; set; } = "";
    [MaxLength(450)] public string ApprovedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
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


/// <summary>Actual maintenance labor posting with immutable rate and cost snapshots.</summary>
public sealed class MaintenanceWorkOrderLaborEntry
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    [Required, MaxLength(450)] public string EmployeeUserId { get; set; } = "";
    [Required, MaxLength(120)] public string Activity { get; set; } = "";
    [Precision(12, 2)] public decimal Minutes { get; set; }
    [Precision(18, 6)] public decimal RatePerMinuteSnapshot { get; set; }
    [Precision(18, 2)] public decimal CostAmount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndedAtUtc { get; set; }
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Equipment downtime incident with production impact and immutable cost-rate snapshot.</summary>
public sealed class MaintenanceDowntimeEvent
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long WorkOrderId { get; set; }
    [Required, MaxLength(160)] public string Reason { get; set; } = "";
    [Required, MaxLength(30)] public string DowntimeCategory { get; set; } = "Breakdown";
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndedAtUtc { get; set; }
    [Precision(12, 2)] public decimal DowntimeMinutes { get; set; }
    [Precision(12, 2)] public decimal ProductionImpactMinutes { get; set; }
    [Precision(18, 6)] public decimal RatePerMinuteSnapshot { get; set; }
    [Precision(18, 2)] public decimal CostAmount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}