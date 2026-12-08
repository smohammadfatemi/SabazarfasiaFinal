namespace SabaWorkPortal.Models;

public enum PersonnelEmploymentStatus
{
    Active = 1,
    OnLeave = 2,
    Suspended = 3,
    Terminated = 4,
    Inactive = 5
}

/// <summary>
/// Tenant-scoped personnel directory record. Sensitive identity and payroll/bank
/// identifiers are intentionally excluded; payroll remains a separately permissioned phase.
/// </summary>
public sealed class PersonnelRecord
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string EmployeeNumber { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Department { get; set; } = "";
    public string PositionTitle { get; set; } = "";
    public PersonnelEmploymentStatus EmploymentStatus { get; set; } = PersonnelEmploymentStatus.Active;
    public DateOnly? HireDate { get; set; }
    public string? WorkEmail { get; set; }
    public string? WorkPhone { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}