using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum FinanceCashTransactionType { Receipt = 1, Payment = 2, TransferIn = 3, TransferOut = 4 }
public enum FinanceCashTransactionStatus { Draft = 1, PendingApproval = 2, Approved = 3, Posted = 4, Cancelled = 5 }
public enum FinanceCheckBookStatus { Active = 1, Closed = 2, Exhausted = 3, Cancelled = 4 }
public enum FinanceCheckType { Received = 1, Issued = 2 }
public enum FinanceCheckStatus { Draft = 1, Issued = 2, Received = 3, Endorsed = 4, Deposited = 5, Presented = 6, Collected = 7, Returned = 8, Bounced = 9, Cancelled = 10, Voided = 11 }
public enum FinanceBankStatementStatus { Draft = 1, Imported = 2, Reconciling = 3, Reconciled = 4, Closed = 5 }
public enum FinanceBankStatementLineStatus { Unmatched = 1, Matched = 2, Ignored = 3 }
public enum FinanceBankReconciliationStatus { Draft = 1, InProgress = 2, Completed = 3, Approved = 4, Reopened = 5 }

public sealed class FinanceCashbox
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public int GeneralLedgerAccountId { get; set; }
    [MaxLength(450)] public string? CustodianUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceCashTransaction
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int CashboxId { get; set; }
    public int? CounterCashboxId { get; set; }
    [Required, MaxLength(40)] public string Number { get; set; } = "";
    public FinanceCashTransactionType Type { get; set; }
    public FinanceCashTransactionStatus Status { get; set; } = FinanceCashTransactionStatus.Draft;
    [Precision(19, 4)] public decimal Amount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateOnly TransactionDate { get; set; }
    [MaxLength(160)] public string? CounterpartyName { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public int? JournalId { get; set; }
    public long? JournalLineId { get; set; }
    public int? PaymentDocumentId { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    [MaxLength(450)] public string? PostedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PostedAtUtc { get; set; }
}

public sealed class FinanceCheckBook
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int BankAccountId { get; set; }
    [Required, MaxLength(40)] public string BookNumber { get; set; } = "";
    [MaxLength(32)] public string? Series { get; set; }
    [Required, MaxLength(40)] public string StartNumber { get; set; } = "";
    [Required, MaxLength(40)] public string EndNumber { get; set; } = "";
    [MaxLength(40)] public string? NextNumber { get; set; }
    public FinanceCheckBookStatus Status { get; set; } = FinanceCheckBookStatus.Active;
    public DateOnly? IssuedDate { get; set; }
    [MaxLength(120)] public string? BranchName { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceCheck
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public FinanceCheckType Type { get; set; }
    public FinanceCheckStatus Status { get; set; } = FinanceCheckStatus.Draft;
    public int? CheckBookId { get; set; }
    public int? BankAccountId { get; set; }
    public int? PaymentDocumentId { get; set; }
    [Required, MaxLength(40)] public string CheckNumber { get; set; } = "";
    [MaxLength(32)] public string? Series { get; set; }
    [MaxLength(64)] public string? SerialNumber { get; set; }
    [MaxLength(64)] public string? SayadNumber { get; set; }
    [Precision(19, 4)] public decimal Amount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateOnly? IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    [MaxLength(160)] public string? DrawerOrPayee { get; set; }
    [MaxLength(120)] public string? BankName { get; set; }
    [MaxLength(120)] public string? BranchName { get; set; }
    [MaxLength(40)] public string? BranchCode { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public int? JournalId { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceCheckStatusHistory
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int CheckId { get; set; }
    public FinanceCheckStatus? PreviousStatus { get; set; }
    public FinanceCheckStatus NewStatus { get; set; }
    public DateOnly EffectiveDate { get; set; }
    [MaxLength(100)] public string? ReferenceNumber { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
    [Required, MaxLength(450)] public string ChangedByUserId { get; set; } = "";
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceBankStatement
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int BankAccountId { get; set; }
    [Required, MaxLength(48)] public string StatementNumber { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    [Precision(19, 4)] public decimal OpeningBalance { get; set; }
    [Precision(19, 4)] public decimal ClosingBalance { get; set; }
    public FinanceBankStatementStatus Status { get; set; } = FinanceBankStatementStatus.Draft;
    [MaxLength(260)] public string? SourceFileName { get; set; }
    [Required, MaxLength(450)] public string ImportedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceBankStatementLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int StatementId { get; set; }
    public int LineNumber { get; set; }
    public DateOnly TransactionDate { get; set; }
    public DateOnly? ValueDate { get; set; }
    [MaxLength(100)] public string? ExternalReference { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    [Precision(19, 4)] public decimal Debit { get; set; }
    [Precision(19, 4)] public decimal Credit { get; set; }
    [Precision(19, 4)] public decimal? RunningBalance { get; set; }
    public FinanceBankStatementLineStatus Status { get; set; } = FinanceBankStatementLineStatus.Unmatched;
    public int? JournalId { get; set; }
    public long? JournalLineId { get; set; }
    public int? PaymentDocumentId { get; set; }
    [MaxLength(450)] public string? MatchedByUserId { get; set; }
    public DateTime? MatchedAtUtc { get; set; }
}

public sealed class FinanceBankReconciliation
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int StatementId { get; set; }
    [Required, MaxLength(40)] public string ReconciliationNumber { get; set; } = "";
    public FinanceBankReconciliationStatus Status { get; set; } = FinanceBankReconciliationStatus.Draft;
    [Precision(19, 4)] public decimal StatementClosingBalance { get; set; }
    [Precision(19, 4)] public decimal BookBalance { get; set; }
    [Precision(19, 4)] public decimal Difference { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}
