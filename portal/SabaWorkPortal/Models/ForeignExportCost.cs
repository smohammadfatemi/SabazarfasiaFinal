using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ForeignExportCostCategory
{
    CustomsDuty = 0,
    Clearance = 1,
    Commission = 2,
    Inspection = 3,
    PortCharges = 4,
    StorageDemurrage = 5,
    BankCharges = 6,
    OtherDirect = 7
}

public enum ForeignExportCostStatus
{
    Draft = 0,
    Approved = 1,
    Voided = 2
}

/// <summary>Company-scoped direct export expense with immutable FX conversion snapshot and approval/void history.</summary>
public sealed class ForeignExportCost
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ForeignExportOrderId { get; set; }
    public int? ShipmentId { get; set; }
    public ForeignExportCostCategory Category { get; set; }
    [Required, MaxLength(240)] public string Description { get; set; } = "";
    [MaxLength(160)] public string VendorName { get; set; } = "";
    [MaxLength(80)] public string InvoiceReference { get; set; } = "";
    public DateOnly ExpenseDate { get; set; }
    [Precision(19, 4)] public decimal Amount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "";
    [Precision(19, 8)] public decimal RateToBaseSnapshot { get; set; }
    [Precision(19, 4)] public decimal BaseAmountSnapshot { get; set; }
    public ForeignExportCostStatus Status { get; set; } = ForeignExportCostStatus.Draft;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string? VoidedByUserId { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    [MaxLength(1000)] public string VoidReason { get; set; } = "";
    [Timestamp] public byte[] RowVersion { get; set; } = [];

    public ForeignExportOrder? ExportOrder { get; set; }
    public ForeignExportShipment? Shipment { get; set; }
}
