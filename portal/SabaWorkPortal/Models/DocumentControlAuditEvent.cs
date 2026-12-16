using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class DocumentControlAuditEvent
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int DocumentId { get; set; }
    public int? RevisionId { get; set; }
    public int? ChangeRequestId { get; set; }
    [Required, MaxLength(64)] public string EventType { get; set; } = "";
    [MaxLength(2000)] public string Details { get; set; } = "";
    [Required, MaxLength(450)] public string ActorUserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}