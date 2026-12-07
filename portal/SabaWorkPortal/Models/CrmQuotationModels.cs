using System.ComponentModel.DataAnnotations;
namespace SabaWorkPortal.Models;
public enum CrmQuotationStatus { Draft, Submitted, Quoted, PendingCommercialApproval, PendingFinanceApproval, Approved, SentToCustomer, Accepted, Rejected, Expired, Cancelled, Superseded }
public enum CrmQuotationApprovalType { Commercial, Finance }
public sealed class CrmQuotation
{
 public int CompanyId {get;set;} public int Id {get;set;} [MaxLength(40)] public string DocumentNumber {get;set;} = "";
 public int PriceRequestId {get;set;} public int CustomerId {get;set;} [MaxLength(450)] public string OwnerUserId {get;set;} = "";
 [MaxLength(450)] public string CreatedByUserId {get;set;} = ""; public DateTime IssuedAtUtc {get;set;} public DateTime? ValidUntilUtc {get;set;}
 public int? ValidityDays {get;set;} public int? ProductionLeadTimeDays {get;set;} [MaxLength(2000)] public string PaymentTerms {get;set;} = "";
 [MaxLength(2000)] public string DeliveryTerms {get;set;} = ""; [MaxLength(4000)] public string CommercialNotes {get;set;} = "";
 [MaxLength(3)] public string CurrencyCode {get;set;} = ""; public decimal Subtotal {get;set;} public decimal DiscountTotal {get;set;}
 public decimal TaxTotal {get;set;} public decimal FeesTotal {get;set;} public decimal GrandTotal {get;set;} public CrmQuotationStatus Status {get;set;} = CrmQuotationStatus.Draft;
 public int RevisionNumber {get;set;} = 1; public int? SupersedesQuotationId {get;set;} [MaxLength(160)] public string? FinalInvoiceReference {get;set;}
 public DateTime CreatedAtUtc {get;set;} = DateTime.UtcNow; public DateTime UpdatedAtUtc {get;set;} = DateTime.UtcNow;
 public ICollection<CrmQuotationLine> Lines {get;set;} = new List<CrmQuotationLine>(); public ICollection<CrmQuotationApproval> Approvals {get;set;} = new List<CrmQuotationApproval>(); public ICollection<CrmQuotationAuditEvent> AuditEvents {get;set;} = new List<CrmQuotationAuditEvent>();
}
public sealed class CrmQuotationLine
{
 public int CompanyId {get;set;} public int Id {get;set;} public int QuotationId {get;set;} public int LineNumber {get;set;}
 [MaxLength(100)] public string ProductGroup {get;set;} = ""; [MaxLength(100)] public string ProductCodeSnapshot {get;set;} = "";
 [MaxLength(240)] public string ProductNameSnapshot {get;set;} = ""; [MaxLength(2000)] public string Description {get;set;} = "";
 [MaxLength(32)] public string Unit {get;set;} = ""; public decimal Quantity {get;set;} public decimal UnitPrice {get;set;}
 public decimal DiscountAmount {get;set;} public decimal TaxAmount {get;set;} public decimal FeesAmount {get;set;} public decimal LineTotal {get;set;}
 public CrmQuotation? Quotation {get;set;} public ICollection<CrmQuotationTechnicalSpec> TechnicalSpecifications {get;set;} = new List<CrmQuotationTechnicalSpec>();
}
public sealed class CrmQuotationTechnicalSpec
{
 public int CompanyId {get;set;} public int Id {get;set;} public int QuotationLineId {get;set;} public int DisplayOrder {get;set;}
 [MaxLength(120)] public string Label {get;set;} = ""; [MaxLength(500)] public string Value {get;set;} = "";
 [MaxLength(40)] public string Unit {get;set;} = ""; [MaxLength(500)] public string SourceNote {get;set;} = "";
}
public sealed class CrmQuotationApproval
{
 public int CompanyId {get;set;} public int Id {get;set;} public int QuotationId {get;set;} public CrmQuotationApprovalType ApprovalType {get;set;}
 public bool Approved {get;set;} [MaxLength(450)] public string ActorUserId {get;set;} = ""; [MaxLength(1000)] public string Comments {get;set;} = "";
 public DateTime ActedAtUtc {get;set;} = DateTime.UtcNow;
}
public sealed class CrmQuotationAuditEvent
{
 public int CompanyId {get;set;} public int Id {get;set;} public int QuotationId {get;set;} [MaxLength(80)] public string Action {get;set;} = "";
 [MaxLength(40)] public string? PreviousStatus {get;set;} [MaxLength(40)] public string? NewStatus {get;set;} public int RevisionNumber {get;set;}
 [MaxLength(450)] public string ActorUserId {get;set;} = ""; [MaxLength(2000)] public string Details {get;set;} = ""; public DateTime OccurredAtUtc {get;set;} = DateTime.UtcNow;
}
