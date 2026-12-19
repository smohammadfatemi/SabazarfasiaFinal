namespace SabaWorkPortal.Models;

public enum CrmOpportunityStage { Qualification = 0, NeedsAnalysis = 1, Proposal = 2, Negotiation = 3, Won = 4, Lost = 5 }

/// <summary>A tenant-owned sales opportunity linked to a customer.</summary>
public sealed class CrmOpportunity
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal? Amount { get; set; }
    public string? CurrencyCode { get; set; }
    public int ProbabilityPercent { get; set; }
    public CrmOpportunityStage Stage { get; set; } = CrmOpportunityStage.Qualification;
    public DateTime? ExpectedCloseAtUtc { get; set; }
    public string OwnerUserId { get; set; } = "";
    public string Source { get; set; } = "";
    public string Competitor { get; set; } = "";
    public string LossReason { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
