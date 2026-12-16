using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class KnowledgeArticle
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? CategoryId { get; set; }
    public int? ParentArticleId { get; set; }

    [Required, MaxLength(40)]
    public string TemplateCode { get; set; } = "PROCEDURE";

    [Required, MaxLength(24)]
    public string Status { get; set; } = "Draft";

    [Required, MaxLength(20)]
    public string AccessScope { get; set; } = "Company";

    public int VersionNumber { get; set; } = 1;
    public int? ReviewIntervalMonths { get; set; }
    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
    public string? RejectionReason { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = "";

    [Required, MaxLength(80)]
    public string Category { get; set; } = "عمومی";

    [MaxLength(1000)]
    public string Summary { get; set; } = "";

    [Required]
    public string Content { get; set; } = "";

    [MaxLength(500)]
    public string Tags { get; set; } = "";

    public bool IsPublished { get; set; }
    public bool IsPinned { get; set; }
    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }
    [MaxLength(450)]
    public string? UpdatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
}