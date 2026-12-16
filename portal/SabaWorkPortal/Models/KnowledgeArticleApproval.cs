namespace SabaWorkPortal.Models;

public sealed class KnowledgeArticleApproval
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int ArticleId { get; set; }
    public int StageOrder { get; set; }
    public string StageCode { get; set; } = "";
    public int AssignedGroupId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? DecisionByUserId { get; set; }
    public DateTime? DecisionAtUtc { get; set; }
    public string? Comments { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}