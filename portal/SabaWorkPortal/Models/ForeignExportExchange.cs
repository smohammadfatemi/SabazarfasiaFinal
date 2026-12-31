using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum ForeignExportExchangeCommitmentStatus
{
    Draft = 0,
    Active = 1,
    Fulfilled = 2,
    Cancelled = 3
}

/// <summary>Company-scoped foreign-currency repatriation obligation tied to an export contract.</summary>
public sealed class ForeignExportExchangeCommitment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ForeignExportOrderId { get; set; }
    [Required, MaxLength(60)] public string CommitmentNumber { get; set; } = "";
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "";
    [Precision(19, 4)] public decimal RequiredAmount { get; set; }
    public DateOnly? DueDate { get; set; }
    [MaxLength(80)] public string ObligationBasis { get; set; } = "Contract";
    [Precision(9, 4)] public decimal? ObligationPercent { get; set; }
    public ForeignExportExchangeCommitmentStatus Status { get; set; } = ForeignExportExchangeCommitmentStatus.Draft;
    [MaxLength(2000)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public ForeignExportOrder? ExportOrder { get; set; }
}

/// <summary>Immutable allocation of an already-settled foreign-currency receipt to an export commitment.</summary>
public sealed class ForeignExportExchangeAllocation
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CommitmentId { get; set; }
    public int ReceiptDocumentId { get; set; }
    public int ExchangeRateId { get; set; }
    [Precision(19, 4)] public decimal AllocatedAmount { get; set; }
    [Precision(19, 4)] public decimal BankFeeAmount { get; set; }
    [Precision(19, 8)] public decimal RateToBaseSnapshot { get; set; }
    [Precision(19, 4)] public decimal BaseAmountSnapshot { get; set; }
    [MaxLength(500)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
    public ForeignExportExchangeCommitment? Commitment { get; set; }
    public FinancePaymentDocument? ReceiptDocument { get; set; }
    public FinanceExchangeRate? ExchangeRate { get; set; }
}

/// <summary>Append-only correction record that reverses part or all of an exchange allocation.</summary>
public sealed class ForeignExportExchangeAllocationReversal
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int AllocationId { get; set; }
    [Precision(19, 4)] public decimal ReversedAmount { get; set; }
    [Required, MaxLength(1000)] public string Reason { get; set; } = "";
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime ReversedAtUtc { get; set; } = DateTime.UtcNow;
    public ForeignExportExchangeAllocation? Allocation { get; set; }
}
