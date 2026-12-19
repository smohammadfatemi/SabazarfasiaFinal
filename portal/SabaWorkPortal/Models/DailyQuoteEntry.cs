using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class DailyQuoteEntry
{
    public long Id { get; set; }
    [Required, MaxLength(120)] public string SourceId { get; set; } = "";
    [Required, MaxLength(2000)] public string Text { get; set; } = "";
    [MaxLength(200)] public string Author { get; set; } = "ناشناس";
    [Required, MaxLength(100)] public string SourceName { get; set; } = "";
    [Required, MaxLength(500)] public string SourceUrl { get; set; } = "";
    [Required, MaxLength(8)] public string Language { get; set; } = "fa";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
