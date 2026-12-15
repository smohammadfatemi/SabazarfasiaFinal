using System.ComponentModel.DataAnnotations;
namespace SabaWorkPortal.Models;
public enum PurchaseRequestStatus { Draft = 1, Submitted = 2, Approved = 3, Rejected = 4, ConvertedToOrder = 5, Cancelled = 6 }
public sealed class ProcurementSupplier
{
 public int CompanyId { get; set; } public int Id { get; set; }
 [Required, MaxLength(40)] public string SupplierCode { get; set; } = "";
 [Required, MaxLength(200)] public string LegalName { get; set; } = "";
 [MaxLength(32)] public string? NationalId { get; set; }
 [MaxLength(32)] public string? EconomicCode { get; set; }
 [MaxLength(160)] public string? ContactName { get; set; }
 [MaxLength(40)] public string? Phone { get; set; }
 [MaxLength(160)] public string? Email { get; set; }
 [MaxLength(1000)] public string? Address { get; set; }
 [MaxLength(1000)] public string? PaymentTerms { get; set; }
 [MaxLength(2000)] public string? Notes { get; set; }
 public bool IsActive { get; set; } = true;
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
}
public sealed class PurchaseRequest
{
 public int CompanyId { get; set; } public int Id { get; set; }
 [Required, MaxLength(48)] public string RequestNumber { get; set; } = "";
 [Required, MaxLength(450)] public string RequesterUserId { get; set; } = "";
 [Required, MaxLength(450)] public string OwnerUserId { get; set; } = "";
 [Required, MaxLength(300)] public string Purpose { get; set; } = "";
 [MaxLength(2000)] public string? Justification { get; set; }
 [MaxLength(40)] public string? CostCenterCode { get; set; }
 public DateTime RequiredByDate { get; set; }
 public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Draft;
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
 public DateTime? SubmittedAtUtc { get; set; }
 public DateTime? ApprovedAtUtc { get; set; }
 public DateTime? RejectedAtUtc { get; set; }
 [MaxLength(450)] public string? ReviewedByUserId { get; set; }
 [MaxLength(1000)] public string? ReviewComment { get; set; }
 public ICollection<PurchaseRequestLine> Lines { get; set; } = new List<PurchaseRequestLine>();
}
public sealed class PurchaseRequestLine
{
 public int CompanyId { get; set; } public int Id { get; set; }
 public int PurchaseRequestId { get; set; } public int LineNumber { get; set; }
 public int? InventoryItemId { get; set; }
 [Required, MaxLength(240)] public string ItemDescription { get; set; } = "";
 [Required, MaxLength(30)] public string Unit { get; set; } = "";
 public decimal RequestedQuantity { get; set; }
 public decimal? EstimatedUnitPrice { get; set; }
 [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
 [MaxLength(1000)] public string? TechnicalSpecification { get; set; }
 [MaxLength(80)] public string? SpecificationRevision { get; set; }
 public PurchaseRequest? PurchaseRequest { get; set; }
 public InventoryItem? InventoryItem { get; set; }
}
public enum ProcurementRfqStatus { Open = 1, Closed = 2, Awarded = 3, Cancelled = 4 }
public enum ProcurementQuotationStatus { Submitted = 1, Selected = 2, Rejected = 3, Withdrawn = 4 }

public sealed class ProcurementRfq
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [Required, MaxLength(48)] public string RfqNumber { get; set; } = "";
    public int PurchaseRequestId { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ClosingAtUtc { get; set; }
    public ProcurementRfqStatus Status { get; set; } = ProcurementRfqStatus.Open;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string? EvaluatedByUserId { get; set; }
    public DateTime? EvaluatedAtUtc { get; set; }
    [MaxLength(1000)] public string? EvaluationComment { get; set; }
    public ICollection<ProcurementRfqInvitation> Invitations { get; set; } = new List<ProcurementRfqInvitation>();
    public ICollection<ProcurementQuotation> Quotations { get; set; } = new List<ProcurementQuotation>();
}

public sealed class ProcurementRfqInvitation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int RfqId { get; set; }
    public int SupplierId { get; set; }
    public DateTime InvitedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string InvitedByUserId { get; set; } = "";
    public ProcurementRfq? Rfq { get; set; }
    public ProcurementSupplier? Supplier { get; set; }
}

public sealed class ProcurementQuotation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int RfqId { get; set; }
    public int SupplierId { get; set; }
    [Required, MaxLength(80)] public string QuotationNumber { get; set; } = "";
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ValidUntilUtc { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public ProcurementQuotationStatus Status { get; set; } = ProcurementQuotationStatus.Submitted;
    [MaxLength(2000)] public string? Notes { get; set; }
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ProcurementQuotationLine> Lines { get; set; } = new List<ProcurementQuotationLine>();
}

public sealed class ProcurementQuotationLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public int PurchaseRequestLineId { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal LeadTimeDays { get; set; }
    [MaxLength(1000)] public string? TechnicalDeviation { get; set; }
    public ProcurementQuotation? Quotation { get; set; }
    public PurchaseRequestLine? PurchaseRequestLine { get; set; }
}
public enum PurchaseOrderStatus { Draft = 1, Issued = 2, PartiallyReceived = 3, Received = 4, Cancelled = 5 }

public sealed class PurchaseOrder
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [Required, MaxLength(48)] public string OrderNumber { get; set; } = "";
    public int RfqId { get; set; }
    public int QuotationId { get; set; }
    public int SupplierId { get; set; }
    public int PurchaseRequestId { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime? IssuedAtUtc { get; set; }
    [MaxLength(450)] public string? IssuedByUserId { get; set; }
    public DateTime? ExpectedDeliveryAtUtc { get; set; }
    [MaxLength(2000)] public string? TermsAndConditions { get; set; }
    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
}

public sealed class PurchaseOrderLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int PurchaseOrderId { get; set; }
    public int PurchaseRequestLineId { get; set; }
    public int QuotationLineId { get; set; }
    public int? InventoryItemId { get; set; }
    [Required, MaxLength(240)] public string ItemDescription { get; set; } = "";
    [Required, MaxLength(30)] public string Unit { get; set; } = "";
    public decimal OrderedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [MaxLength(1000)] public string? TechnicalSpecification { get; set; }
    [MaxLength(80)] public string? SpecificationRevision { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
}
public enum ProcurementGoodsReceiptStatus { Received = 1, QualityPending = 2, Completed = 3, Rejected = 4, Cancelled = 5 }

public sealed class ProcurementGoodsReceipt
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [Required, MaxLength(48)] public string ReceiptNumber { get; set; } = "";
    public int PurchaseOrderId { get; set; }
    [MaxLength(80)] public string? SupplierDeliveryNote { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string ReceivedByUserId { get; set; } = "";
    public ProcurementGoodsReceiptStatus Status { get; set; } = ProcurementGoodsReceiptStatus.QualityPending;
    [MaxLength(1000)] public string? Notes { get; set; }
    public ICollection<ProcurementGoodsReceiptLine> Lines { get; set; } = new List<ProcurementGoodsReceiptLine>();
}

public sealed class ProcurementGoodsReceiptLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ReceiptId { get; set; }
    public int PurchaseOrderLineId { get; set; }
    public int InventoryItemId { get; set; }
    public long InventoryLotId { get; set; }
    public long InventoryMovementId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
}
public sealed class ProcurementServiceAcceptance
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int PurchaseOrderLineId { get; set; }
    [Required, MaxLength(450)] public string AcceptedByUserId { get; set; } = "";
    public DateTime AcceptedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(2000)] public string AcceptanceEvidence { get; set; } = "";
}
public enum SupplierInvoiceStatus { Matched = 1, Disputed = 2, Approved = 3, Rejected = 4 }

public sealed class SupplierInvoice
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public int PurchaseOrderId { get; set; }
    public int? FinanceJournalId { get; set; }
    [Required, MaxLength(80)] public string SupplierInvoiceNumber { get; set; } = "";
    public DateTime InvoiceDateUtc { get; set; }
    public DateTime? DueDateUtc { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public SupplierInvoiceStatus Status { get; set; } = SupplierInvoiceStatus.Disputed;
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal TotalAmount { get; set; }
    [Required, MaxLength(450)] public string RecordedByUserId { get; set; } = "";
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? MatchedAtUtc { get; set; }
    [MaxLength(2000)] public string? MatchSummary { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(1000)] public string? ApprovalComment { get; set; }
    [MaxLength(450)] public string? RejectedByUserId { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    [MaxLength(1000)] public string? RejectionReason { get; set; }
    public ICollection<SupplierInvoiceLine> Lines { get; set; } = new List<SupplierInvoiceLine>();
}

public sealed class SupplierInvoiceLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SupplierInvoiceId { get; set; }
    public int PurchaseOrderLineId { get; set; }
    public decimal InvoicedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}