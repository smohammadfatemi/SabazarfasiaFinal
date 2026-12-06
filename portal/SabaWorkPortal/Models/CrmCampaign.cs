namespace SabaWorkPortal.Models;

public enum CrmCampaignChannel { Email = 0, Sms = 1, Phone = 2, Event = 3, Other = 4 }
public enum CrmCampaignStatus { Draft = 0, Scheduled = 1, Active = 2, Completed = 3, Cancelled = 4 }

/// <summary>
/// A planned marketing campaign. This entity never sends messages; delivery requires a separately
/// authorized, consent-aware integration.
/// </summary>
public sealed class CrmCampaign
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int TargetGroupId { get; set; }
    public string Name { get; set; } = "";
    public CrmCampaignChannel Channel { get; set; } = CrmCampaignChannel.Email;
    public CrmCampaignStatus Status { get; set; } = CrmCampaignStatus.Draft;
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string Objective { get; set; } = "";
    public decimal? Budget { get; set; }
    public string? CurrencyCode { get; set; }
    public DateTime? ScheduledAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
