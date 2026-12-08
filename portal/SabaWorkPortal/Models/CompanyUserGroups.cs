namespace SabaWorkPortal.Models;

public sealed class CompanyUserGroup
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string GroupType { get; set; } = "Department";
    public string Description { get; set; } = "";
    public string? ManagerUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedByUserId { get; set; } = "";
    public ICollection<CompanyUserGroupMember> Members { get; set; } = new List<CompanyUserGroupMember>();
}

// Membership records are tenant-scoped and are resolved against active company membership in the admin workflow.
public sealed class CompanyUserGroupMember
{
    public int CompanyId { get; set; }
    public int GroupId { get; set; }
    public string UserId { get; set; } = "";
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string AssignedByUserId { get; set; } = "";
    public CompanyUserGroup Group { get; set; } = null!;
}
