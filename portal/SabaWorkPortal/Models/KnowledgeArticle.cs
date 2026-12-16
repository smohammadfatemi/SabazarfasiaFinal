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