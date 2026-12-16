namespace SabaWorkPortal.Models;

public sealed class KnowledgeArticleTemplate
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string RequiredSectionsJson { get; set; } = "[]";
    public string Guidance { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}