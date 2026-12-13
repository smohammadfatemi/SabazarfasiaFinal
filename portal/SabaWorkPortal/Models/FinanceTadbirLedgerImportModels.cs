using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum FinanceTadbirLedgerImportStatus
{
    Posted = 1,
    NeedsReview = 2,
    Skipped = 3
}

/// <summary>Period-specific, auditable mapping from Tadbir's historical chart to the Portal chart.</summary>
public sealed class FinanceTadbirAccountMapping
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int FiscalPeriodId { get; set; }
    public int SourceFiscalPeriodId { get; set; }
    public int SourceAccountId { get; set; }
    [Required, MaxLength(64)] public string SourceAccountCode { get; set; } = "";
    [Required, MaxLength(200)] public string SourceAccountName { get; set; } = "";
    [MaxLength(64)] public string? SourceParentAccountCode { get; set; }
    public short SourceLevel { get; set; }
    public short SourceCategory { get; set; }
    public int PortalAccountId { get; set; }
    public bool RequiresReview { get; set; }
    [MaxLength(1000)] public string? ReviewNote { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "system:tadbir-import";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string? UpdatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>Idempotency and reconciliation control for each source journal, including skipped exceptions.</summary>
public sealed class FinanceTadbirJournalImport
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int SourceFiscalPeriodId { get; set; }
    public int SourceTransactionId { get; set; }
    public int SourceSanadNo { get; set; }
    public DateOnly? SourceDate { get; set; }
    public int SourceLineCount { get; set; }
    public int ImportedLineCount { get; set; }
    public int OmittedLineCount { get; set; }
    [Precision(28, 4)] public decimal SourceDebit { get; set; }
    [Precision(28, 4)] public decimal SourceCredit { get; set; }
    [Precision(28, 4)] public decimal Difference { get; set; }
    public FinanceTadbirLedgerImportStatus Status { get; set; }
    public int? JournalId { get; set; }
    [MaxLength(1000)] public string? ReviewReason { get; set; }
    [Required, MaxLength(64)] public string SourcePayloadSha256 { get; set; } = "";
    [Required, MaxLength(450)] public string ImportedByUserId { get; set; } = "system:tadbir-import";
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceTadbirJournalLineImport
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long? JournalLineId { get; set; }
    public int SourceFiscalPeriodId { get; set; }
    public int SourceTransactionId { get; set; }
    public int SourceArticleId { get; set; }
    public int SourceDetailAccountId { get; set; }
    public int SourceCostCenterCode { get; set; }
    public int SourceProjectCode { get; set; }
    public int SourceCurrencyId { get; set; }
    [Precision(28, 6)] public decimal SourceCurrencyValue { get; set; }
    [Precision(28, 6)] public decimal OriginalDebit { get; set; }
    [Precision(28, 6)] public decimal OriginalCredit { get; set; }
    [MaxLength(200)] public string? NormalizationNote { get; set; }
    [Required, MaxLength(64)] public string SourcePayloadSha256 { get; set; } = "";
}