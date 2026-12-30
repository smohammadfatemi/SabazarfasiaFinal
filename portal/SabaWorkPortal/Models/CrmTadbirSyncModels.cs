namespace SabaWorkPortal.Models;

public enum CrmSyncRunStatus
{
    Running = 0,
    Completed = 1,
    CompletedWithErrors = 2,
    Failed = 3,
    Cancelled = 4
}

public enum CrmSyncItemStatus
{
    Pending = 0,
    Processing = 1,
    Created = 2,
    Updated = 3,
    Skipped = 4,
    Failed = 5
}

/// <summary>
/// Maps a stable source-system identity to a portal entity. ExternalPartition preserves
/// source dimensions such as Tadbir fiscal period where an integer Id is not globally unique.
/// </summary>
public sealed class CrmExternalMapping
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public string SourceSystem { get; set; } = "Tadbir";
    public string SourceEntityType { get; set; } = "";
    public string ExternalPartition { get; set; } = "";
    public string ExternalId { get; set; } = "";
    public string TargetEntityType { get; set; } = "";
    public long TargetEntityId { get; set; }
    public string? ExternalVersion { get; set; }
    public string? LastPayloadHash { get; set; }
    public DateTime FirstSeenAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>One auditable, retryable CRM synchronization attempt.</summary>
public sealed class CrmSyncRun
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public string SourceSystem { get; set; } = "Tadbir";
    public string Direction { get; set; } = "Import";
    public string Trigger { get; set; } = "Manual";
    public CrmSyncRunStatus Status { get; set; } = CrmSyncRunStatus.Running;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAtUtc { get; set; }
    public string RequestedByUserId { get; set; } = "";
    public string? CorrelationId { get; set; }
    public int TotalItems { get; set; }
    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public int FailedCount { get; set; }
    public string? ErrorSummary { get; set; }
}

/// <summary>Per-record idempotency and diagnostic record belonging to a sync run.</summary>
public sealed class CrmSyncItem
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public long SyncRunId { get; set; }
    public string SourceEntityType { get; set; } = "";
    public string ExternalPartition { get; set; } = "";
    public string ExternalId { get; set; } = "";
    public string TargetEntityType { get; set; } = "";
    public long? TargetEntityId { get; set; }
    public string Operation { get; set; } = "Upsert";
    public CrmSyncItemStatus Status { get; set; } = CrmSyncItemStatus.Pending;
    public string? PayloadHash { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int AttemptCount { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAtUtc { get; set; }
}
