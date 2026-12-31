using Microsoft.AspNetCore.Identity;
namespace SabaWorkPortal.Models;
public class PortalUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public string Department { get; set; } = "";
    public string? ProfilePhotoPath { get; set; }
}
public enum TicketStatus { ثبت_شده, بررسی, ارجاع_شده, در_حال_انجام, منتظر_کاربر, حل_شده, بسته }
public enum TicketPriority { کم, معمولی, زیاد, فوری }
public class ServiceRequest
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string TicketCode { get; set; } = "";
    public string RequesterId { get; set; } = "";
    public string Category { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public string Department { get; set; } = "";
    public string DeviceOrAsset { get; set; } = "";
    public TicketPriority Priority { get; set; } = TicketPriority.معمولی;
    public TicketStatus Status { get; set; } = TicketStatus.ثبت_شده;
    public string? AssignedTechnicianId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
}
public class WorkProject
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public DateTime DateStart { get; set; }
    public DateTime? DateEnd { get; set; }
    public int ProgressPercent { get; set; }
    public string Status { get; set; } = "تعریف‌شده";
}
public class ProjectMember
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string UserId { get; set; } = "";
    public string AddedByUserId { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public WorkProject? Project { get; set; }
}
public class ProjectTask
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string AssigneeId { get; set; } = "";
    public DateTime? DueAt { get; set; } public DateTime? PlannedStartAt { get; set; } public int DurationWorkingDays { get; set; } = 1; public DateTime? ActualStartAt { get; set; } public DateTime? ActualFinishAt { get; set; } public int ProgressPercent { get; set; }
    public string Status { get; set; } = "برای انجام";
    public TicketPriority Priority { get; set; } = TicketPriority.معمولی;
    public WorkProject? Project { get; set; }
}
public class ProjectTaskDependency { public int CompanyId { get; set; } public int Id { get; set; } public int ProjectId { get; set; } public int PredecessorTaskId { get; set; } public int SuccessorTaskId { get; set; } public string Type { get; set; } = "FinishToStart"; public int LagWorkingDays { get; set; } public string CreatedByUserId { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow; } public class PortalModule
{
    public int Id { get; set; }
    public string ModuleKey { get; set; } = "";
    public string PersianTitle { get; set; } = "";
    public bool Enabled { get; set; } = true;
}
public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public ICollection<UserCompanyMembership> Memberships { get; set; } = new List<UserCompanyMembership>();
}
public class UserCompanyMembership
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int CompanyId { get; set; }
    public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
    public string? VoipExtension { get; set; }
    public Company? Company { get; set; }
}
public class CompanyModuleSetting
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string ModuleKey { get; set; } = "";
    public bool Enabled { get; set; }
}

public class PortalNotification
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}

public class PortalDirectMessage
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string SenderId { get; set; } = "";
    public string RecipientId { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
    public ICollection<PortalMessageAttachment> Attachments { get; set; } = new List<PortalMessageAttachment>();
}
public class PortalMessageAttachment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int MessageId { get; set; }
    public string StoredName { get; set; } = "";
    public string OriginalName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public PortalDirectMessage? Message { get; set; }
}

public class PortalActivityLog
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public string ActionKey { get; set; } = "";
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public string Description { get; set; } = "";
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class PortalActivityLogArchive
{
    public long Id { get; set; }
    public long OriginalActivityLogId { get; set; }
    public int CompanyId { get; set; }
    public string UserId { get; set; } = "";
    public string ActionKey { get; set; } = "";
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public string Description { get; set; } = "";
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime ArchivedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum CrmCustomerStatus { Lead, Active, Inactive }
public class CrmCustomer
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Organization { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string OwnerUserId { get; set; } = "";
    public CrmCustomerStatus Status { get; set; } = CrmCustomerStatus.Lead;
    public DateTime? NextFollowUpAt { get; set; }
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public class CrmActivity
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string UserId { get; set; } = "";
    public string ActivityType { get; set; } = "تماس";
    public string Summary { get; set; } = "";
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime? NextFollowUpAt { get; set; }
}

/// <summary>
/// Read-only call detail imported from the existing Issabel/Asterisk PBX.
/// Recording media stays on the PBX; this table stores only its reference.
/// </summary>
public class VoipCall
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public string Provider { get; set; } = "issabel-asterisk";
    public string ExternalCallId { get; set; } = "";
    public int? CustomerId { get; set; }
    public string CallerNumber { get; set; } = "";
    public string CallerNumberNormalized { get; set; } = "";
    public string CalledNumber { get; set; } = "";
    public string CalledNumberNormalized { get; set; } = "";
    public string? Extension { get; set; }
    public string Direction { get; set; } = "unknown";
    public string Disposition { get; set; } = "unknown";
    public DateTime StartedAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public int DurationSeconds { get; set; }
    public string? RecordingReference { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public CrmCustomer? Customer { get; set; }
}


public enum CrmPriceRequestStatus { Draft, Submitted, Quoted, Accepted, Rejected, Expired, Cancelled }

public class CrmPriceRequest
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string TrackingCode { get; set; } = "";
    public int CustomerId { get; set; }
    public string OwnerUserId { get; set; } = "";
    public string CreatedByUserId { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal? Amount { get; set; }
    public string? CurrencyCode { get; set; }
    public CrmPriceRequestStatus Status { get; set; } = CrmPriceRequestStatus.Draft;
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? QuotedAtUtc { get; set; }
    public DateTime? ValidUntilUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public string InternalNotes { get; set; } = "";
    public CrmCustomer? Customer { get; set; }
}


/// <summary>Private, tenant-scoped notes and optional reminders for a portal user.</summary>
public class PortalNote
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime? ReminderAtUtc { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}


public class ProjectPhase
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int SequenceOrder { get; set; }
    public DateTime PlannedStart { get; set; }
    public DateTime PlannedEnd { get; set; }
    public DateTime? ActualStart { get; set; }
    public DateTime? ActualEnd { get; set; }
    public int ProgressPercent { get; set; }
    public string Status { get; set; } = "برنامه‌ریزی‌شده";
    public string OwnerUserId { get; set; } = "";
    public WorkProject? Project { get; set; }
}

public class ProjectMilestone
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int? PhaseId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime PlannedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string OwnerUserId { get; set; } = "";
    public WorkProject? Project { get; set; }
    public ProjectPhase? Phase { get; set; }
}

public class ProjectRisk
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int Probability { get; set; } = 3;
    public int Impact { get; set; } = 3;
    public string ResponsePlan { get; set; } = "";
    public string OwnerUserId { get; set; } = "";
    public string Status { get; set; } = "باز";
    public DateTime IdentifiedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewAt { get; set; }
    public WorkProject? Project { get; set; }
}

public class ProjectBaseline
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = "";
    public DateTime BaselineStart { get; set; }
    public DateTime? BaselineEnd { get; set; }
    public decimal ApprovedBudget { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public string Notes { get; set; } = "";
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsCurrent { get; set; }
    public WorkProject? Project { get; set; }
}

public class ProjectProgressReport
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public DateTime ReportDate { get; set; }
    public int PlannedPercent { get; set; }
    public int ActualPercent { get; set; }
    public decimal ActualCost { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public string Notes { get; set; } = "";
    public string ReportedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public WorkProject? Project { get; set; }
}


/// <summary>Company-owned equipment and its custody history anchor.</summary>
public class UserEquipment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string AssetTag { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public string SerialNumber { get; set; } = "";
    public string Location { get; set; } = "";
    public string Condition { get; set; } = "سالم";
    public string Status { get; set; } = "موجود در انبار";
    public string? AssignedUserId { get; set; }
    public DateTime? AssignedAtUtc { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public DateTime? PurchasedAt { get; set; }
    public decimal? PurchasePrice { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedByUserId { get; set; } = "";
}
