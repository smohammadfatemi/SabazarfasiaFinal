using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

/// <summary>Company-scoped, hash-verified file attached to one export business record.</summary>
public sealed class ForeignTradeDocument
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(24)] public string RelatedEntityType { get; set; } = "";
    public int RelatedEntityId { get; set; }
    [Required, MaxLength(40)] public string DocumentCategory { get; set; } = "";
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(260)] public string OriginalFileName { get; set; } = "";
    [Required, MaxLength(12)] public string FileExtension { get; set; } = "";
    [Required, MaxLength(120)] public string ContentType { get; set; } = "application/octet-stream";
    [Required, MaxLength(180)] public string StoredFileName { get; set; } = "";
    [Required, MaxLength(64)] public string Sha256 { get; set; } = "";
    public long FileSize { get; set; }
    [MaxLength(1000)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string UploadedByUserId { get; set; } = "";
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}
