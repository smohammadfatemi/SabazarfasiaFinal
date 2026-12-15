using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum SupplierPaymentStatus { Submitted = 1, Approved = 2, Posted = 3, Rejected = 4 }

public sealed class SupplierPayment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [Required, MaxLength(48)] public string PaymentNumber { get; set; } = "";
    public int SupplierId { get; set; }
    public int? BankAccountId { get; set; }
    public int? FinanceJournalId { get; set; }
    public DateTime PaymentDateUtc { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Required, MaxLength(40)] public string PaymentMethod { get; set; } = "BankTransfer";
    [MaxLength(120)] public string? BankReference { get; set; }
    public decimal Amount { get; set; }
    public SupplierPaymentStatus Status { get; set; } = SupplierPaymentStatus.Submitted;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAtUtc { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(1000)] public string? ApprovalComment { get; set; }
    [MaxLength(450)] public string? RejectedByUserId { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    [MaxLength(1000)] public string? RejectionReason { get; set; }
    [MaxLength(450)] public string? PostedByUserId { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    [MaxLength(120)] public string? ExternalTransactionReference { get; set; }
    public ICollection<SupplierPaymentAllocation> Allocations { get; set; } = new List<SupplierPaymentAllocation>();
}

public sealed class SupplierPaymentAllocation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SupplierPaymentId { get; set; }
    public int SupplierInvoiceId { get; set; }
    public decimal Amount { get; set; }
}
