namespace SabaWorkPortal.Models;

public class CorrespondenceRecord
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Direction { get; set; } = "Incoming";
    public string Subject { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string RecipientName { get; set; } = "";
    public string? ExternalReference { get; set; }
    public DateTime DocumentDateUtc { get; set; } = DateTime.UtcNow.Date;
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public string Status { get; set; } = "Registered";
    public string Priority { get; set; } = "Normal";
    public string Summary { get; set; } = "";
    public string CreatedByUserId { get; set; } = "";
    public string? AssignedToUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
