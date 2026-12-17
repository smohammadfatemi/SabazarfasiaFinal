using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class ControlledDocument
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string DocumentCode { get; set; } = "";
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(24)] public string DocumentType { get; set; } = "Form";
    [Required, MaxLength(40)] public string Version { get; set; } = "1.0";
    [Required, MaxLength(32)] public string Status { get; set; } = "PendingApproval";
    [Required, MaxLength(260)] public string OriginalFileName { get; set; } = "";
    [Required, MaxLength(180)] public string StoredFileName { get; set; } = "";
    [Required, MaxLength(120)] public string ContentType { get; set; } = "application/octet-stream";
    [MaxLength(64)] public string Sha256 { get; set; } = "";
    public long FileSize { get; set; }
    [MaxLength(450)] public string UploadedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? EffectiveAtUtc { get; set; }
    public DateTime? SupersededAtUtc { get; set; }
    public bool IsCurrent { get; set; } = true;
}

public sealed class DocumentChangeRequest
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int ControlledDocumentId { get; set; }
    [Required, MaxLength(2000)] public string ChangeReason { get; set; } = "";
    [Required, MaxLength(32)] public string Status { get; set; } = "PendingApproval";
    [MaxLength(450)] public string RequestedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    [MaxLength(450)] public string? AssignedControllerUserId { get; set; }
    [MaxLength(2000)] public string? DecisionNote { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
    public DateTime? AppliedAtUtc { get; set; }
}
