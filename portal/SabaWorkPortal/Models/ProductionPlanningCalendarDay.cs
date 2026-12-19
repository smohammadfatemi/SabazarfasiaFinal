using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public sealed class ProductionPlanningCalendarDay
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public DateOnly WorkDate { get; set; }
    public bool IsWorkingDay { get; set; }
    [Precision(12, 2)] public decimal AvailableMinutes { get; set; }
    [MaxLength(80)] public string? ShiftPattern { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
