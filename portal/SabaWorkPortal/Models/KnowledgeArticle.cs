using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class KnowledgeArticle
{
    public int Id { get; set; }
    public int CompanyId { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = "";

    [Required, MaxLength(80)]
    public string Category { get; set; } = "عمومی";

    public int? CategoryId { get; set; }
    public int? TemplateId { get; set; }

    [MaxLength(1000)]
    public string Summary { get; set; } = "";

    [Required]
    public string Content { get; set; } = "";

    [MaxLength(500)]
    public string Tags { get; set; } = "";

    [Required, MaxLength(24)]
    public string Status { get; set; } = KnowledgeArticleStates.Draft;

    [Required, MaxLength(24)]
    public string AccessLevel { get; set; } = KnowledgeAccessLevels.Company;

    [MaxLength(500)]
    public string AllowedRolesCsv { get; set; } = "";

    [MaxLength(500)]
    public string AllowedGroupIdsCsv { get; set; } = "";

    [MaxLength(450)]
    public string? OwnerUserId { get; set; }

    public int CurrentApprovalStep { get; set; }
    public int Version { get; set; } = 1;
    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
    public DateTime? ReviewDueAtUtc { get; set; }

    [MaxLength(450)]
    public string? ApprovedByUserId { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }
    public bool IsPublished { get; set; }
    public bool IsPinned { get; set; }

    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }

    [MaxLength(450)]
    public string? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }

    public KnowledgeCategory? CategoryNode { get; set; }
    public KnowledgeTemplate? Template { get; set; }
    public ICollection<KnowledgeApprovalRecord> ApprovalRecords { get; set; } = new List<KnowledgeApprovalRecord>();
    public ICollection<KnowledgeArticleVersion> Versions { get; set; } = new List<KnowledgeArticleVersion>();
}