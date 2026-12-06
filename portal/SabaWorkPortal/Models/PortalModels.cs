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
    public DateTime? DueAt { get; set; }
    public string Status { get; set; } = "برای انجام";
    public TicketPriority Priority { get; set; } = TicketPriority.معمولی;
    public WorkProject? Project { get; set; }
}
public class PortalModule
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

public enum CorrespondenceDirection { Incoming, Outgoing, Internal }
public enum CorrespondenceStatus { Draft, Registered, InReview, Referred, AwaitingResponse, Answered, Archived, Cancelled }
public enum CorrespondencePriority { Normal, Important, Urgent, Immediate }

/// <summary>Tenant-scoped official correspondence register item.</summary>
public class AdministrativeCorrespondence
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string RegistryNumber { get; set; } = "";
    public CorrespondenceDirection Direction { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string RecipientName { get; set; } = "";
    public string? SenderOrganization { get; set; }
    public string? RecipientOrganization { get; set; }
    public string? OriginDepartment { get; set; }
    public string? DestinationDepartment { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public string? AssignedToUserId { get; set; }
    public CorrespondenceStatus Status { get; set; } = CorrespondenceStatus.Draft;
    public CorrespondencePriority Priority { get; set; } = CorrespondencePriority.Normal;
    public bool IsConfidential { get; set; }
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
    public int? ParentCorrespondenceId { get; set; }
    public string? ExternalReference { get; set; }
    public string? Tags { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AdministrativeCorrespondenceEvent
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CorrespondenceId { get; set; }
    public string ActorUserId { get; set; } = "";
    public string EventType { get; set; } = "";
    public string Description { get; set; } = "";
    public CorrespondenceStatus? PreviousStatus { get; set; }
    public CorrespondenceStatus? NewStatus { get; set; }
    public string? AssignedToUserId { get; set; }
    public string? Department { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]