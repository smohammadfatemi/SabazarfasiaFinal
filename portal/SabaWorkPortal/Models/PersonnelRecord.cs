namespace SabaWorkPortal.Models;

public enum PersonnelEmploymentStatus
{
    Active = 1,
    OnLeave = 2,
    Suspended = 3,
    Terminated = 4,
    Inactive = 5,
    PendingReview = 6
}

/// <summary>
/// Tenant-scoped personnel directory record. Payroll and bank identifiers are excluded.
/// External source keys are retained only to make controlled imports idempotent.
/// </summary>
public sealed class PersonnelRecord
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string EmployeeNumber { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? FatherName { get; set; }
    public string? NationalCode { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string Department { get; set; } = "";
    public string PositionTitle { get; set; } = "";
    public string? EmploymentType { get; set; }
    public PersonnelEmploymentStatus EmploymentStatus { get; set; } = PersonnelEmploymentStatus.Active;
    public bool EmploymentStatusConfirmed { get; set; } = true;
    public DateOnly? HireDate { get; set; }
    public string? WorkEmail { get; set; }
    public string? WorkPhone { get; set; }
    public string? MobilePhone { get; set; }
    public string? HomePhone { get; set; }
    public string? PersonalEmail { get; set; }
    public string? HomeAddress { get; set; }
    public string? Notes { get; set; }
    public string? ExternalSource { get; set; }
    public int? ExternalRecordId { get; set; }
    public string? ExternalEmployeeCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
