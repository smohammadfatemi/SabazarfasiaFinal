namespace SabaWorkPortal.Models;

public enum PersonnelLeaveStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public sealed class PersonnelEmploymentOrder
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int PersonnelId { get; set; }
    public string OrderNumber { get; set; } = "";
    public DateOnly IssueDate { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public string Department { get; set; } = "";
    public string PositionTitle { get; set; } = "";
    public string? JobTitle { get; set; }
    public string? EmploymentType { get; set; }
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PersonnelLeaveRequest
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int PersonnelId { get; set; }
    public string LeaveType { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal RequestedDays { get; set; }
    public string Reason { get; set; } = "";
    public PersonnelLeaveStatus Status { get; set; } = PersonnelLeaveStatus.Pending;
    public string RequestedByUserId { get; set; } = "";
    public string? ReviewedByUserId { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNote { get; set; }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]