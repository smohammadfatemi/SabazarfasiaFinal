using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

/// <summary>
/// Immutable one-time copy of source-system data. The portal has no runtime dependency on Tadbir.
/// </summary>
public sealed class FinanceTadbirImportBatch
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string SourceSystem { get; set; } = "Tadbir";
    [Required, MaxLength(128)] public string SourceDatabase { get; set; } = "";
    [Required, MaxLength(128)] public string SourceServer { get; set; } = "";
    public DateTime SourceSnapshotAtUtc { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string ImportedByUserId { get; set; } = "";
    public int ImportedRowCount { get; set; }
    public int ImportedTableCount { get; set; }
    [MaxLength(64)] public string? Sha256 { get; set; }
    [MaxLength(4000)] public string? ControlSummaryJson { get; set; }
    [MaxLength(40)] public string Status { get; set; } = "Completed";
    public bool IsReadOnlyArchive { get; set; } = true;
}

public sealed class FinanceTadbirImportRow
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int BatchId { get; set; }
    [Required, MaxLength(128)] public string SourceTable { get; set; } = "";
    [Required, MaxLength(160)] public string SourceKey { get; set; } = "";
    [MaxLength(160)] public string? ParentSourceKey { get; set; }
    public int? SourceFiscalPeriodId { get; set; }
    [Required] public string PayloadJson { get; set; } = "{}";
    [Required, MaxLength(64)] public string RowSha256 { get; set; } = "";
}
