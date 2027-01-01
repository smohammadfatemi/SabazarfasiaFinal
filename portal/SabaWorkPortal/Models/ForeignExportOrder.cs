using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum ForeignExportOrderStatus
{
    Draft,
    Contracted,
    InProduction,
    ReadyForShipment,
    Shipped,
    Closed,
    Cancelled
}

/// <summary>
/// Export-specific contract and shipment control linked to an existing sales order.
/// Tenant ownership is enforced through the composite company/sales-order key.
/// </summary>
public sealed class ForeignExportOrder
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SalesOrderId { get; set; }

    [MaxLength(60)] public string ExportContractNumber { get; set; } = "";
    [MaxLength(80)] public string BuyerReference { get; set; } = "";
    [MaxLength(100)] public string DestinationCountry { get; set; } = "";
    [MaxLength(120)] public string DestinationPort { get; set; } = "";
    [MaxLength(3)] public string IncotermsCode { get; set; } = "";
    [MaxLength(40)] public string PaymentInstrument { get; set; } = "";
    [MaxLength(160)] public string CustomsBroker { get; set; } = "";
    [MaxLength(80)] public string ExportLicenseNumber { get; set; } = "";
    [MaxLength(2000)] public string Notes { get; set; } = "";

    public DateTime? PlannedShipmentDateUtc { get; set; }
    public DateTime? ActualShipmentDateUtc { get; set; }
    public ForeignExportOrderStatus Status { get; set; } = ForeignExportOrderStatus.Draft;

    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public SalesOrder? SalesOrder { get; set; }
}
