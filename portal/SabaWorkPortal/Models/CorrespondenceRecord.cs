namespace SabaWorkPortal.Models;

public enum CorrespondenceDirection { Incoming = 1, Outgoing = 2 }
public enum CorrespondenceStatus { Registered = 1, UnderReview = 2, Replied = 3, Closed = 4 }
public enum CorrespondencePriority { Normal = 1, Important = 2, Urgent = 3 }

public sealed class CorrespondenceRecord
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string TrackingNumber { get; set; } = "";
    public CorrespondenceDirection Direction { get; set; }
    public string Subject { get; set; } = "";
    public string Counterparty { get; set; } = "";
    public string? ExternalReference { get; set; }
    public string? Department { get; set; }
    public string? Body { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public string? AssignedToUserId { get; set; }
    public CorrespondenceStatus Status { get; set; } = CorrespondenceStatus.Registered;
    public CorrespondencePriority Priority { get; set; } = CorrespondencePriority.Normal;
    public bool IsConfidential { get; set; }
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
