using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public static class KnowledgeArticleStates
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string InReview = "InReview";
    public const string NeedsRevision = "NeedsRevision";
    public const string Rejected = "Rejected";
    public const string Published = "Published";
    public const string Archived = "Archived";
}

public static class KnowledgeAccessLevels
{
    public const string Company = "Company";
    public const string Roles = "Roles";
    public const string Groups = "Groups";
    public const string Restricted = "Restricted";
}

public sealed class KnowledgeCategory
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? ParentCategoryId { get; set; }
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(1000)] public string Description { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    [Required, MaxLength(24)] public string DefaultAccessLevel { get; set; } = KnowledgeAccessLevels.Company;
    public int? RequiredTemplateId { get; set; }
    public bool RequiresApproval { get; set; } = true;
    public int ReviewCycleDays { get; set; } = 365;
    [MaxLength(80)] public string? OwnerRole { get; set; }
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public KnowledgeCategory? Parent { get; set; }
    public ICollection<KnowledgeCategory> Children { get; set; } = new List<KnowledgeCategory>();
    public ICollection<KnowledgeArticle> Articles { get; set; } = new List<KnowledgeArticle>();
}

public sealed class KnowledgeTemplate
{
    public int Id { get; set; }
    public int? CompanyId { get; set; }
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string NameFa { get; set; } = "";
    [Required, MaxLength(120)] public string NameEn { get; set; } = "";
    [MaxLength(1000)] public string DescriptionFa { get; set; } = "";
    [MaxLength(1000)] public string DescriptionEn { get; set; } = "";
    public string RequiredHeadingsFaJson { get; set; } = "[]";
    public string RequiredHeadingsEnJson { get; set; } = "[]";
    public int Version { get; set; } = 1;
    public bool IsSystemTemplate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<KnowledgeArticle> Articles { get; set; } = new List<KnowledgeArticle>();
}

public sealed class KnowledgeApprovalRule
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? CategoryId { get; set; }
    public int StepOrder { get; set; }
    [Required, MaxLength(80)] public string ApproverRole { get; set; } = "CompanyAdmin";
    [MaxLength(450)] public string? ApproverUserId { get; set; }
    public int? ApproverGroupId { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public KnowledgeCategory? Category { get; set; }
}

public sealed class KnowledgeApprovalRecord
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int ArticleId { get; set; }
    public int StepOrder { get; set; }
    [Required, MaxLength(80)] public string ApproverRole { get; set; } = "CompanyAdmin";
    [MaxLength(450)] public string? ApproverUserId { get; set; }
    [Required, MaxLength(24)] public string Decision { get; set; } = "Pending";
    [MaxLength(2000)] public string Comments { get; set; } = "";
    [MaxLength(450)] public string? ActorUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
    public KnowledgeArticle Article { get; set; } = null!;
}

public sealed class KnowledgeArticleVersion
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int ArticleId { get; set; }
    public int VersionNumber { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(120)] public string CategorySnapshot { get; set; } = "";
    public int? CategoryId { get; set; }
    public int? TemplateId { get; set; }
    [MaxLength(1000)] public string Summary { get; set; } = "";
    [Required] public string Content { get; set; } = "";
    [MaxLength(500)] public string Tags { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = KnowledgeArticleStates.Draft;
    [MaxLength(24)] public string AccessLevel { get; set; } = KnowledgeAccessLevels.Company;
    [MaxLength(500)] public string AllowedRolesCsv { get; set; } = "";
    [MaxLength(500)] public string AllowedGroupIdsCsv { get; set; } = "";
    [MaxLength(1000)] public string ChangeSummary { get; set; } = "";
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public KnowledgeArticle Article { get; set; } = null!;
}