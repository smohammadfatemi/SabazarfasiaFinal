using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum ForeignExportTransportMode { Sea = 1, Air = 2, Road = 3, Rail = 4, Multimodal = 5 }
public enum ForeignExportShipmentStatus { Draft = 0, Booked = 1, CustomsCleared = 2, Dispatched = 3, InTransit = 4, Delivered = 5, Cancelled = 6 }

/// <summary>
/// A tenant-owned export shipment. Its export contract and customs declaration must belong
/// to the same sales order and company; actual inventory posting is handled by a separate
/// idempotent dispatch operation, never by editing this header.
/// </summary>
public sealed class ForeignExportShipment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public int ForeignExportOrderId { get; set; }
    public int ForeignCustomsDeclarationId { get; set; }

    [Required, MaxLength(50)] public string ShipmentNumber { get; set; } = "";
    public ForeignExportTransportMode TransportMode { get; set; } = ForeignExportTransportMode.Sea;
    public ForeignExportShipmentStatus Status { get; set; } = ForeignExportShipmentStatus.Draft;
    [MaxLength(160)] public string CarrierName { get; set; } = "";
    [MaxLength(80)] public string CarrierBookingReference { get; set; } = "";
    [MaxLength(100)] public string BillOfLadingNumber { get; set; } = "";
    [MaxLength(30)] public string ContainerNumber { get; set; } = "";
    [MaxLength(50)] public string SealNumber { get; set; } = "";
    [MaxLength(100)] public string VesselOrFlightNumber { get; set; } = "";
    [MaxLength(60)] public string VoyageNumber { get; set; } = "";
    [MaxLength(120)] public string DeparturePort { get; set; } = "";
    [MaxLength(120)] public string DestinationPort { get; set; } = "";
    public DateTime? PlannedDepartureAtUtc { get; set; }
    public DateTime? ActualDepartureAtUtc { get; set; }
    public DateTime? EstimatedArrivalAtUtc { get; set; }
    public DateTime? ActualArrivalAtUtc { get; set; }
    public decimal FreightAmount { get; set; }
    [Required, MaxLength(3)] public string FreightCurrencyCode { get; set; } = "";
    public decimal InsuranceAmount { get; set; }
    [Required, MaxLength(3)] public string InsuranceCurrencyCode { get; set; } = "";
    [MaxLength(2000)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] RowVersion { get; set; } = [];

    public ICollection<ForeignExportShipmentLine> Lines { get; set; } = new List<ForeignExportShipmentLine>();
    public ICollection<ForeignExportShipmentContainer> Containers { get; set; } = new List<ForeignExportShipmentContainer>();
}

public sealed class ForeignExportShipmentLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public int SalesOrderId { get; set; }
    public int SalesOrderLineId { get; set; }
    public int? InventoryItemId { get; set; }
    public long? InventoryLotId { get; set; }
    [Required, MaxLength(64)] public string ProductCodeSnapshot { get; set; } = "";
    [Required, MaxLength(200)] public string ProductNameSnapshot { get; set; } = "";
    [Required, MaxLength(40)] public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public int PackageCount { get; set; }
    public decimal NetWeightKg { get; set; }
    public decimal GrossWeightKg { get; set; }
}

public sealed class ForeignExportShipmentStatusEvent
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public ForeignExportShipmentStatus FromStatus { get; set; }
    public ForeignExportShipmentStatus ToStatus { get; set; }
    [MaxLength(1000)] public string Note { get; set; } = "";
    [Required, MaxLength(450)] public string ChangedByUserId { get; set; } = "";
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
