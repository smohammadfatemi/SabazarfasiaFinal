using System.ComponentModel.DataAnnotations;
namespace SabaWorkPortal.Models;
public enum InventoryCountStatus { Draft = 1, Approved = 2, Cancelled = 3 }
public sealed class InventoryCount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string CountNumber { get; set; } = "";
    public int WarehouseLocationId { get; set; }
    public InventoryCountStatus Status { get; set; } = InventoryCountStatus.Draft;
    [MaxLength(1000)] public string? Notes { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public WarehouseLocation? WarehouseLocation { get; set; }
    public ICollection<InventoryCountLine> Lines { get; set; } = new List<InventoryCountLine>();
}
public sealed class InventoryCountLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int InventoryCountId { get; set; }
    public int InventoryItemId { get; set; }
    public decimal BookQuantity { get; set; }
    public decimal? CountedQuantity { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public InventoryCount? InventoryCount { get; set; }
    public InventoryItem? InventoryItem { get; set; }
}