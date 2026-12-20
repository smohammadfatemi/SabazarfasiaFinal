using SabaWorkPortal.Models;

namespace SabaWorkPortal.Models;

/// <summary>
/// Append-only CRM opportunity stage transition evidence. Historical rows are never synthesized:
/// events exist only for transitions observed after this feature is installed.
/// </summary>
public sealed class CrmOpportunityStageEvent
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int OpportunityId { get; set; }
    public CrmOpportunityStage? FromStage { get; set; }
    public CrmOpportunityStage ToStage { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string ChangedByUserId { get; set; } = "";
    public string LossReason { get; set; } = "";
    public decimal? AmountSnapshot { get; set; }
    public string? CurrencyCodeSnapshot { get; set; }
    public int ProbabilityPercentSnapshot { get; set; }
    public DateTime? ExpectedCloseAtUtcSnapshot { get; set; }
    public string SourceSnapshot { get; set; } = "";
}
