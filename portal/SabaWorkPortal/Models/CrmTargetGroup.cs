namespace SabaWorkPortal.Models;

public sealed class CrmTargetGroup
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    // Stable, versioned JSON criteria; never store a materialized customer list.
    public string CriteriaJson { get; set; } = "{}";
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
