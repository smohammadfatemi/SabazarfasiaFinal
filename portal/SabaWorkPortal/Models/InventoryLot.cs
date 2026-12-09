using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum InventoryLotQualityStatus
{
    Quarantined = 1,
    Released = 2,
    Rejected = 3
}

public sealed class InventoryLot
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int InventoryItemId { get; set; }

    [Required, MaxLength(48)]
    public string LotCode { get; set; } = "";

    [MaxLength(160)]
    public string? SupplierName { get; set; }

    [MaxLength(80)]
    public string? SupplierLotCode { get; set; }

    [MaxLength(80)]
    public string? ReceivingDocumentNumber { get; set; }

    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiryDate { get; set; }
    public InventoryLotQualityStatus QualityStatus { get; set; } = InventoryLotQualityStatus.Quarantined;

    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(18,6)")]
    public decimal UnitCost { get; set; }

    [Required, MaxLength(3)]
    public string CurrencyCode { get; set; } = "IRR";

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public InventoryItem? InventoryItem { get; set; }
}