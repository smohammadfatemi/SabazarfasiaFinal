namespace SabaWorkPortal.Models;

public sealed class KnowledgeCategory
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? ParentCategoryId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string DefaultTemplateCode { get; set; } = "PROCEDURE";
    public int RequiredApprovalStages { get; set; } = 3;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}