namespace SabaWorkPortal.Models;

public sealed class ServiceRequestSlaPolicy
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public TicketPriority Priority { get; set; }
    public int FirstResponseTargetMinutes { get; set; }
    public int ResolutionTargetMinutes { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string UpdatedByUserId { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}