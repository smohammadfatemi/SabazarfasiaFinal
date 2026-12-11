using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ProductionMaterialReservationStatus
{
    Active = 1,
    Released = 2,
    Consumed = 3
}

/// <summary>
/// Lot- and warehouse-specific reservation of released inventory for a production order.
/// Active quantities reduce free stock but do not create an inventory movement.
/// </summary>
public sealed class ProductionMaterialReservation
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long ProductionOrderId { get; set; }
    public int ComponentItemId { get; set; }
    public long InventoryLotId { get; set; }
    public int WarehouseLocationId { get; set; }
    [Precision(18, 6)] public decimal Quantity { get; set; }
    public ProductionMaterialReservationStatus Status { get; set; } = ProductionMaterialReservationStatus.Active;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
}
