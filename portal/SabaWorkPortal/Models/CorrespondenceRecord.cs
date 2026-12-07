using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum CorrespondenceDirection { Incoming = 1, Outgoing = 2 }
public enum CorrespondenceStatus { Registered = 1, UnderReview = 2, Replied = 3, Closed = 4 }
public enum CorrespondencePriority { Normal = 1, Important = 2, Urgent = 3 }

/// <summary>Company-scoped official correspondence register entry.</summary>
public sealed class CorrespondenceRecord
{
    public int CompanyId { get; set; }
    public int Id { get; set; }

    [MaxLength(40)]
    public string TrackingNumber { get; set; } = "";

    public CorrespondenceDirection Direction { get; set; }

    [Required, MaxLength(200)]
    public string Subject { get; set; } = "";

    [Required, MaxLength(160)]
    public string Counterparty { get; set; } = "";

    [MaxLength(100)]
    public string? ExternalReference { get; set; }

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(8000)]
    public string? Body { get; set; }

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    [MaxLength(450)]
    public string? AssignedToUserId { get; set; }

    public CorrespondenceStatus Status { get; set; } = CorrespondenceStatus.Registered;
    public CorrespondencePriority Priority { get; set; } = CorrespondencePriority.Normal;
    public bool IsConfidential { get; set; }
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}