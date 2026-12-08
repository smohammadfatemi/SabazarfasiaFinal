namespace SabaWorkPortal.Models;

public sealed class CompanyMenuPermission
{
    public int CompanyId { get; set; }
    public string Role { get; set; } = "";
    public string MenuKey { get; set; } = "";
    public bool IsAllowed { get; set; }
    public string UpdatedByUserId { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}