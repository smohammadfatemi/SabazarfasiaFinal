using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

/// <summary>
/// A company-scoped analytical detail account. Codes retain Tadbir's segmented
/// hierarchy (T1..T8) so historical detail identities remain traceable.
/// </summary>
public sealed class FinanceDetailAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(80)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public int Level { get; set; }
    public int? SourceDetailAccountId { get; set; }
    public int? SourceFiscalPeriodId { get; set; }
    public int? ParentDetailAccountId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool RequiresReview { get; set; }
    [MaxLength(1000)] public string? ReviewNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Defines which detail accounts may be posted against a general-ledger account
/// in a fiscal period. The source identifiers preserve Tadbir reconciliation.
/// </summary>
public sealed class FinanceAccountDetailMapping
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int FiscalPeriodId { get; set; }
    public int AccountId { get; set; }
    public int DetailAccountId { get; set; }
    public bool IsRequired { get; set; }
    public int? SourceDetailAccountId { get; set; }
    public int? SourceFiscalPeriodId { get; set; }
    public bool RequiresReview { get; set; }
    [MaxLength(1000)] public string? ReviewNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
