using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class ControlledDocumentRevision
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int DocumentId { get; set; }
    public int RevisionNumber { get; set; }
    [Required, MaxLength(260)] public string OriginalFileName { get; set; } = "";
    [Required, MaxLength(600)] public string WordStoragePath { get; set; } = "";
    [MaxLength(600)] public string? PdfStoragePath { get; set; }
    [Required, MaxLength(64)] public string ContentSha256 { get; set; } = "";
    [MaxLength(2000)] public string ChangeSummary { get; set; } = "";
    [Required, MaxLength(32)] public string Status { get; set; } = "PendingManager";
    [Required, MaxLength(450)] public string UploadedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? ReviewDueUtc { get; set; }
    public bool IsCurrent { get; set; }
}