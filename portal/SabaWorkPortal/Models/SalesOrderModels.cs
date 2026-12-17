using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum SalesOrderStatus { Draft, Submitted, CommercialApproved, FinanceApproved, Confirmed, PartiallyDelivered, Delivered, Cancelled }
public enum SalesOrderSource { Manual, Quotation, Imported }

public sealed class SalesOrder
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [MaxLength(40)] public string OrderNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public int? QuotationId { get; set; }
    public SalesOrderSource Source { get; set; } = SalesOrderSource.Manual;
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateTime OrderDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RequestedDeliveryDateUtc { get; set; }
    [MaxLength(500)] public string PaymentTerms { get; set; } = "";
    [MaxLength(500)] public string DeliveryTerms { get; set; } = "";
    [MaxLength(4000)] public string Notes { get; set; } = "";
    [MaxLength(450)] public string OwnerUserId { get; set; } = "";
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public CrmCustomer? Customer { get; set; }
    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
    public ICollection<SalesOrderEvent> Events { get; set; } = new List<SalesOrderEvent>();
}

public sealed class SalesOrderLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public int LineNumber { get; set; }
    public int? InventoryItemId { get; set; }
    [MaxLength(64)] public string ProductCode { get; set; } = "";
    [MaxLength(200)] public string ProductNameSnapshot { get; set; } = "";
    [MaxLength(40)] public string Unit { get; set; } = "عدد";
    [MaxLength(2000)] public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public InventoryItem? InventoryItem { get; set; }
}

public sealed class SalesOrderEvent
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int SalesOrderId { get; set; }
    [MaxLength(450)] public string ActorUserId { get; set; } = "";
    [MaxLength(80)] public string ActionKey { get; set; } = "";
    public SalesOrderStatus? PreviousStatus { get; set; }
    public SalesOrderStatus? NewStatus { get; set; }
    [MaxLength(1000)] public string? Comment { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public SalesOrder? SalesOrder { get; set; }
}
