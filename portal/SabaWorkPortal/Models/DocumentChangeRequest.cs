using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class DocumentChangeRequest
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int DocumentId { get; set; }
    public int CurrentRevisionNumber { get; set; }
    [Required, MaxLength(450)] public string RequestedByUserId { get; set; } = "";
    [Required, MaxLength(2000)] public string Reason { get; set; } = "";
    [Required, MaxLength(4000)] public string ProposedChanges { get; set; } = "";
    [MaxLength(450)] public string? AssignedEditorUserId { get; set; }
    [Required, MaxLength(450)] public string ManagerUserId { get; set; } = "";
    [Required, MaxLength(32)] public string Status { get; set; } = "PendingManager";
    [MaxLength(2000)] public string? DecisionNote { get; set; }
    [MaxLength(450)] public string? DecidedByUserId { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}