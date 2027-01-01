using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ForeignExportContainerStatus
{
    Planned = 0,
    Booked = 1,
    Stuffed = 2,
    Sealed = 3,
    GateIn = 4,
    Loaded = 5,
    Departed = 6,
    Arrived = 7,
    Released = 8,
    Cancelled = 9
}

/// <summary>
/// A separately traceable container within an export shipment. Company ownership is
/// enforced by the composite foreign key to the shipment.
/// </summary>
public sealed class ForeignExportShipmentContainer
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ShipmentId { get; set; }

    [Required, MaxLength(30)] public string ContainerNumber { get; set; } = "";
    [MaxLength(50)] public string SealNumber { get; set; } = "";
    [MaxLength(20)] public string ContainerType { get; set; } = "";
    [MaxLength(20)] public string SizeCode { get; set; } = "";
    [Precision(18, 3)] public decimal TareWeightKg { get; set; }
    [Precision(18, 3)] public decimal VerifiedGrossMassKg { get; set; }
    public int PackageCount { get; set; }
    [Precision(18, 3)] public decimal NetWeightKg { get; set; }
    [Precision(18, 3)] public decimal GrossWeightKg { get; set; }
    public ForeignExportContainerStatus Status { get; set; } = ForeignExportContainerStatus.Planned;
    public DateTime? StuffedAtUtc { get; set; }
    public DateTime? SealedAtUtc { get; set; }
    public DateTime? GateInAtUtc { get; set; }
    public DateTime? LoadedAtUtc { get; set; }
    [MaxLength(1000)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] RowVersion { get; set; } = [];

    public ForeignExportShipment? Shipment { get; set; }
}
