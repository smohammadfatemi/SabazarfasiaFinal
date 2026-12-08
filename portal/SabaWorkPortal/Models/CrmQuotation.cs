using System;
using System.Collections.Generic;

namespace SabaWorkPortal.Models;

public enum CrmQuotationStatus
{
    Draft,
    Submitted,
    Quoted,
    PendingCommercialApproval,
    PendingFinanceApproval,
    Approved,
    SentToCustomer,
    Accepted,
    Rejected,
    Expired,
    Cancelled,
    Superseded
}

public enum CrmQuotationApprovalType { Commercial, Finance }
public enum CrmQuotationApprovalDecision { Approved, Rejected }

public class CrmQuotation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int? PriceRequestId { get; set; }
    public int CustomerId { get; set; }
    public string DocumentNumber { get; set; } = "";
    public int RevisionNumber { get; set; } = 1;
    public int? SupersedesQuotationId { get; set; }
    public string BuyerContact { get; set; } = "";
    public string OwnerUserId { get; set; } = "";
    public string CreatedByUserId { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public DateTime IssueDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ValidUntilUtc { get; set; }
    public int? ProductionLeadTimeDays { get; set; }
    public string PaymentTerms { get; set; } = "";
    public string DeliveryTerms { get; set; } = "";
    public string CommercialNotes { get; set; } = "";
    public CrmQuotationStatus Status { get; set; } = CrmQuotationStatus.Draft;
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal FeesTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public CrmCustomer? Customer { get; set; }
    public ICollection<CrmQuotationLine> Lines { get; set; } = new List<CrmQuotationLine>();
    public ICollection<CrmQuotationTechnicalSpecification> TechnicalSpecifications { get; set; } = new List<CrmQuotationTechnicalSpecification>();
    public ICollection<CrmQuotationAuditEvent> AuditEvents { get; set; } = new List<CrmQuotationAuditEvent>();
    public ICollection<CrmQuotationApproval> Approvals { get; set; } = new List<CrmQuotationApproval>();
}

public class CrmQuotationLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public int LineNumber { get; set; }
    public string ProductGroup { get; set; } = "";
    public string? ProductCode { get; set; }
    public string ProductNameSnapshot { get; set; } = "";
    public string Description { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal FeesAmount { get; set; }
    public decimal LineTotal { get; set; }
    public CrmQuotation? Quotation { get; set; }
    public ICollection<CrmQuotationTechnicalSpecification> TechnicalSpecifications { get; set; } = new List<CrmQuotationTechnicalSpecification>();
}

public class CrmQuotationTechnicalSpecification
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public int? QuotationLineId { get; set; }
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Unit { get; set; }
    public int DisplayOrder { get; set; }
    public string? SourceNote { get; set; }
}

public class CrmQuotationAuditEvent
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public string ActorUserId { get; set; } = "";
    public string ActionKey { get; set; } = "";
    public CrmQuotationStatus? PreviousStatus { get; set; }
    public CrmQuotationStatus? NewStatus { get; set; }
    public int RevisionNumber { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? Details { get; set; }
}

public class CrmQuotationApproval
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public CrmQuotationApprovalType ApprovalType { get; set; }
    public CrmQuotationApprovalDecision Decision { get; set; }
    public string ActorUserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? Comment { get; set; }
}