using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class ControlledDocument
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [Required, MaxLength(240)] public string Title { get; set; } = "";
    [Required, MaxLength(32)] public string DocumentType { get; set; } = "Form";
    [Required, MaxLength(120)] public string Department { get; set; } = "";
    [Required, MaxLength(450)] public string ManagerUserId { get; set; } = "";
    [MaxLength(450)] public string? CreatedByUserId { get; set; }
    [MaxLength(500)] public string? AllowedRoles { get; set; }
    [Required, MaxLength(32)] public string Status { get; set; } = "Draft";
    public int CurrentRevisionNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}