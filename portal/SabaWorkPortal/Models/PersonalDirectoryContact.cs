namespace SabaWorkPortal.Models;

/// <summary>
/// A private address-book entry owned by one portal user within one company.
/// It intentionally has no relationship to HR personnel, payroll, or employment records.
/// </summary>
public sealed class PersonalDirectoryContact
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string OwnerUserId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Organization { get; set; }
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? WorkPhone { get; set; }
    public string? MobilePhone { get; set; }
    public string? Email { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? PhotoStoragePath { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}