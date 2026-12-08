namespace SabaWorkPortal.Models;

/// <summary>Company-owned registry for formal incoming and outgoing correspondence.</summary>
public sealed class CorrespondenceRegistry
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "دبیرخانه مرکزی";
    public string Code { get; set; } = "MAIN";
    public bool IsActive { get; set; } = true;
    public int CurrentYear { get; set; }
    public int LastIncomingNumber { get; set; }
    public int LastOutgoingNumber { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Immutable-numbered formal letter. A number is assigned only on registration.</summary>
public sealed class CorrespondenceLetter
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int RegistryId { get; set; }
    public string Direction { get; set; } = "Incoming"; // Incoming | Outgoing
    public string Status { get; set; } = "Draft"; // Draft | Registered | Closed | Annulled
    public int? RegisterYear { get; set; }
    public int? RegisterNumber { get; set; }
    public string? RegisterCode { get; set; }
    public string Subject { get; set; } = "";
    public string? SenderName { get; set; }
    public string? SenderOrganization { get; set; }
    public string? SenderReferenceNumber { get; set; }
    public DateTime? SenderLetterDate { get; set; }
    public string? RecipientName { get; set; }
    public string? RecipientOrganization { get; set; }
    public string? SignerUserId { get; set; }
    public string? Classification { get; set; }
    public string? Keywords { get; set; }
    public string? Summary { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public string? RegisteredByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RegisteredAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AnnulmentReason { get; set; }
}

/// <summary>Every handoff is a separate auditable row; history is never overwritten.</summary>
public sealed class CorrespondenceRoute
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public long LetterId { get; set; }
    public string FromUserId { get; set; } = "";
    public string ToUserId { get; set; } = "";
    public string? Note { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime RoutedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SeenAtUtc { get; set; }
    public DateTime? ActionedAtUtc { get; set; }
    public string? ActionNote { get; set; }
}

/// <summary>Metadata for files stored outside the web root.</summary>
public sealed class CorrespondenceAttachment
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public long LetterId { get; set; }
    public string StoredName { get; set; } = "";
    public string OriginalName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string UploadedByUserId { get; set; } = "";
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}
