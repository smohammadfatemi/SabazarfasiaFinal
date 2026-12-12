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