using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum UmiMomGateStatus { Pending = 0, Passed = 1, Blocked = 2, RequiresReview = 3 }
public enum UmiMomEvaluationStatus { Draft = 0, Evaluated = 1, AwaitingApproval = 2, Approved = 3, Rejected = 4 }
public enum UmiMomApprovalDecision { Approve = 0, Reject = 1, ReturnForRevision = 2 }

/// <summary>Versioned, evidence-backed market forecast. Forecast bands are stored separately from point estimates.</summary>
public sealed class UmiMomMarketIntelligence
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [MaxLength(80)] public string ProductCode { get; set; } = "";
    [MaxLength(160)] public string ProductName { get; set; } = "";
    [MaxLength(120)] public string MarketSegment { get; set; } = "";
    [MaxLength(40)] public string RegionCode { get; set; } = "";
    [MaxLength(40)] public string UnitCode { get; set; } = "";
    [MaxLength(20)] public string ScenarioCode { get; set; } = "BASE";
    [MaxLength(120)] public string PriceBasis { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal ForecastQuantity { get; set; }
    public decimal LowerQuantity { get; set; }
    public decimal UpperQuantity { get; set; }
    public decimal? ExpectedNetPrice { get; set; }
    public decimal DataQualityScore { get; set; }
    public decimal? ForecastMae { get; set; }
    public decimal? ForecastRmse { get; set; }
    public decimal? ForecastWape { get; set; }
    public decimal? ForecastBias { get; set; }
    public int? TrainingObservationCount { get; set; }
    public int? BacktestObservationCount { get; set; }
    [MaxLength(64)] public string? TrainingDataSnapshotHash { get; set; }
    public DateTime? ValidUntilUtc { get; set; }
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [MaxLength(120)] public string SourceName { get; set; } = "";
    [MaxLength(500)] public string SourceReference { get; set; } = "";
    [MaxLength(80)] public string ModelVersion { get; set; } = "";
    public decimal? ConfidenceLevel { get; set; }
    public DateTime ObservedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
}

/// <summary>Snapshot assessment for a CRM opportunity; APS ranks action priority and is not monetary EV.</summary>
public sealed class UmiMomOpportunityAssessment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CrmOpportunityId { get; set; }
    public int? MarketIntelligenceId { get; set; }
    public decimal WinProbability { get; set; }
    public decimal ExpectedRevenue { get; set; }
    public decimal IncrementalVariableCost { get; set; }
    public decimal AttributableFixedCost { get; set; }
    public decimal OpportunityCost { get; set; }
    public decimal ExpectedValue { get; set; }
    public decimal ActionPriorityScore { get; set; }
    public UmiMomGateStatus GateStatus { get; set; } = UmiMomGateStatus.Pending;
    [MaxLength(1000)] public string? GateReason { get; set; }
    [MaxLength(4000)] public string FeatureSnapshotJson { get; set; } = "{}";
    [MaxLength(80)] public string ModelVersion { get; set; } = "";
    [MaxLength(450)] public string AssessedByUserId { get; set; } = "";
    public DateTime AssessedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Economic feasibility snapshot for a sales order or qualified opportunity.</summary>
public sealed class UmiMomOrderEvaluation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int? SalesOrderId { get; set; }
    public int? CrmOpportunityId { get; set; }
    [MaxLength(40)] public string EvaluationCode { get; set; } = "";
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public decimal Revenue { get; set; }
    public decimal VariableMaterialCost { get; set; }
    public decimal VariableLaborCost { get; set; }
    public decimal VariableEnergyCost { get; set; }
    public decimal OtherVariableCost { get; set; }
    public decimal AttributableFixedCost { get; set; }
    public decimal OpportunityCost { get; set; }
    public decimal IncrementalFinanceCost { get; set; }
    public decimal ExpectedRiskLoss { get; set; }
    public decimal SharedOverheadDisclosure { get; set; }
    public decimal ContributionMargin { get; set; }
    public decimal IncrementalNetValue { get; set; }
    public decimal BreakEvenQuantity { get; set; }
    public decimal MarginOfSafetyPercent { get; set; }
    public decimal? NetPresentValue { get; set; }
    public decimal? PeakCashDeficit { get; set; }
    public decimal? WorkingCapitalNeed { get; set; }
    public UmiMomEvaluationStatus Status { get; set; } = UmiMomEvaluationStatus.Draft;
    [MaxLength(80)] public string ModelVersion { get; set; } = "";
    [MaxLength(4000)] public string AssumptionsJson { get; set; } = "{}";
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EvaluatedAtUtc { get; set; }
}

/// <summary>Period-level cash flow; projected receipts remain scenario-dependent until realized.</summary>
public sealed class UmiMomCashFlowProjection
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int EvaluationId { get; set; }
    public int PeriodNumber { get; set; }
    [MaxLength(40)] public string ScenarioCode { get; set; } = "BASE";
    public decimal OpeningCash { get; set; }
    public decimal CertainInflows { get; set; }
    public decimal ProbabilisticInflows { get; set; }
    public decimal Outflows { get; set; }
    public decimal ClosingCash { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal DiscountedNetCashFlow { get; set; }
    public UmiMomOrderEvaluation? Evaluation { get; set; }
}

/// <summary>Immutable approval/audit decision. Approval requires an identified authorized approver.</summary>
public sealed class UmiMomDecisionApproval
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    [MaxLength(80)] public string SubjectType { get; set; } = "";
    public int SubjectId { get; set; }
    public UmiMomApprovalDecision Decision { get; set; }
    [MaxLength(450)] public string ApproverUserId { get; set; } = "";
    [MaxLength(120)] public string ApproverRole { get; set; } = "";
    [MaxLength(1000)] public string Reason { get; set; } = "";
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Observed sales history; capacity-constrained periods are explicitly censored and excluded from demand fitting.</summary>
public sealed class UmiMomSalesHistory
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    [MaxLength(80)] public string ProductCode { get; set; } = "";
    [MaxLength(120)] public string MarketSegment { get; set; } = "";
    [MaxLength(40)] public string RegionCode { get; set; } = "";
    [MaxLength(40)] public string UnitCode { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal SoldQuantity { get; set; }
    public bool WasCapacityConstrained { get; set; }
    public decimal DataQualityScore { get; set; }

    public decimal? NetUnitPrice { get; set; }
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [MaxLength(120)] public string SourceName { get; set; } = "";
    [MaxLength(500)] public string SourceReference { get; set; } = "";
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string ImportedByUserId { get; set; } = "";
}

/// <summary>Comparable market price evidence; only records with matching commercial terms should be compared.</summary>
public sealed class UmiMomPriceObservation
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    [MaxLength(80)] public string ProductCode { get; set; } = "";
    [MaxLength(120)] public string GradeSpecification { get; set; } = "";
    [MaxLength(40)] public string GeographyCode { get; set; } = "";
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateOnly ObservedOn { get; set; }
    public decimal ObservedUnitPrice { get; set; }
    [MaxLength(120)] public string DeliveryTerms { get; set; } = "";
    [MaxLength(120)] public string PaymentTerms { get; set; } = "";
    public decimal? VolumeQuantity { get; set; }
    [MaxLength(40)] public string UnitCode { get; set; } = "";
    [MaxLength(120)] public string SourceName { get; set; } = "";
    [MaxLength(500)] public string SourceReference { get; set; } = "";
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string RecordedByUserId { get; set; } = "";
}