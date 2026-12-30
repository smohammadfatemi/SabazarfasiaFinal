namespace SabaWorkPortal.Models;

public sealed class CrmContact
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int? CustomerId { get; set; }
    public string FullName { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string Department { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmContactGroup
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmContactGroupMember
{
    public int CompanyId { get; set; }
    public int ContactGroupId { get; set; }
    public int ContactId { get; set; }
    public string AddedByUserId { get; set; } = "";
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class CrmContactCustomerLink
{
    public int CompanyId { get; set; }
    public int ContactId { get; set; }
    public int CustomerId { get; set; }
    public bool IsPrimary { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
