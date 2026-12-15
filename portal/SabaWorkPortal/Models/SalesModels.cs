using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum SalesOrderStatus
{
    Draft = 1,
    Confirmed = 2,
    PartiallyShipped = 3,
    Shipped = 4,
    Completed = 5,
    Cancelled = 6
}

public enum SalesOrderReservationStatus
{
    Active = 1,
    Consumed = 2,
    Released = 3
}

public sealed class SalesOrder
{
    public long Id { get; set; }
    public int CompanyId { get; set; }

    [Required, MaxLength(40)]
    public string OrderNumber { get; set; } = "";

    public int QuotationId { get; set; }
    public int CustomerId { get; set; }

    [Required, MaxLength(160)]
    public string CustomerNameSnapshot { get; set; } = "";

    [MaxLength(160)]
    public string? BuyerContactSnapshot { get; set; }

    [Required, MaxLength(3)]
    public string CurrencyCode { get; set; } = "IRR";

    [Required, MaxLength(500)]
    public string PaymentTermsSnapshot { get; set; } = "";

    [Required, MaxLength(500)]
    public string DeliveryTermsSnapshot { get; set; } = "";

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    [Precision(18, 2)]
    public decimal DiscountTotal { get; set; }

    [Precision(18, 2)]
    public decimal TaxTotal { get; set; }

    [Precision(18, 2)]
    public decimal FeesTotal { get; set; }

    [Precision(18, 2)]
    public decimal GrandTotal { get; set; }

    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(450)]
    public string? ConfirmedByUserId { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }

    public CrmQuotation? Quotation { get; set; }
    public CrmCustomer? Customer { get; set; }
    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
}

public sealed class SalesOrderLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long SalesOrderId { get; set; }
    public int QuotationLineId { get; set; }
    public int LineNumber { get; set; }
    public int InventoryItemId { get; set; }

    [Required, MaxLength(100)]
    public string ProductCodeSnapshot { get; set; } = "";

    [Required, MaxLength(200)]
    public string ProductNameSnapshot { get; set; } = "";

    [Required, MaxLength(2000)]
    public string DescriptionSnapshot { get; set; } = "";

    [Required, MaxLength(40)]
    public string UnitSnapshot { get; set; } = "";

    [Precision(18, 4)]
    public decimal QuantityOrdered { get; set; }

    [Precision(18, 4)]
    public decimal QuantityShipped { get; set; }

    [Precision(18, 2)]
    public decimal UnitPrice { get; set; }

    [Precision(18, 2)]
    public decimal DiscountAmount { get; set; }

    [Precision(18, 2)]
    public decimal TaxAmount { get; set; }

    [Precision(18, 2)]
    public decimal FeesAmount { get; set; }

    [Precision(18, 2)]
    public decimal LineTotal { get; set; }

    public SalesOrder? SalesOrder { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public ICollection<SalesOrderReservation> Reservations { get; set; } = new List<SalesOrderReservation>();
}

public sealed class SalesOrderReservation
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long SalesOrderId { get; set; }
    public long SalesOrderLineId { get; set; }
    public int InventoryItemId { get; set; }
    public long InventoryLotId { get; set; }
    public int WarehouseLocationId { get; set; }

    [Precision(18, 6)]
    public decimal Quantity { get; set; }

    public SalesOrderReservationStatus Status { get; set; } = SalesOrderReservationStatus.Active;

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ConsumedAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
}

public sealed class SalesOrderAuditEvent
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public long SalesOrderId { get; set; }

    [Required, MaxLength(80)]
    public string ActionKey { get; set; } = "";

    public SalesOrderStatus? PreviousStatus { get; set; }
    public SalesOrderStatus? NewStatus { get; set; }

    [MaxLength(1000)]
    public string? Details { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = "";

    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
