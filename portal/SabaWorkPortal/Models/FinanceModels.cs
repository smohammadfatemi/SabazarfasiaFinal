using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public enum FinanceAccountNature { Debit = 1, Credit = 2 }
public enum FinanceAccountType { Asset = 1, Liability = 2, Equity = 3, Revenue = 4, Expense = 5, CostOfSales = 6, Memorandum = 7 }
public enum FinancePeriodStatus { Open = 1, SoftClosed = 2, Closed = 3 }
public enum FinanceJournalStatus { Draft = 1, Submitted = 2, Approved = 3, Posted = 4, Reversed = 5 }
public enum FinancePaymentMethod { Cash = 1, BankTransfer = 2, Cheque = 3, Card = 4, Other = 5 }
public enum FinancePaymentStatus { Draft = 1, PendingApproval = 2, Approved = 3, Settled = 4, Cancelled = 5, Bounced = 6 }
public enum FinanceTaxKind { VAT = 1, Withholding = 2, Other = 3 }
public enum FinanceAssetStatus { Active = 1, UnderConstruction = 2, Disposed = 3, Retired = 4 }
public enum FinanceDepreciationMethod { StraightLine = 1, DecliningBalance = 2, UnitsOfProduction = 3 }

public sealed class FinanceFiscalPeriod
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public FinancePeriodStatus Status { get; set; } = FinancePeriodStatus.Open;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    [MaxLength(450)] public string? ClosedByUserId { get; set; }
}

public sealed class FinanceAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public int Level { get; set; } = 1;
    public FinanceAccountType AccountType { get; set; }
    public FinanceAccountNature Nature { get; set; }
    public int? ParentAccountId { get; set; }
    public bool IsPosting { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(3)] public string? CurrencyCode { get; set; }
    [MaxLength(1000)] public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceCostCenter
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    public int? ParentCostCenterId { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(450)] public string? ManagerUserId { get; set; }
}

public sealed class FinanceJournal
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string Number { get; set; } = "";
    public DateOnly JournalDate { get; set; }
    public int FiscalPeriodId { get; set; }
    public FinanceJournalStatus Status { get; set; } = FinanceJournalStatus.Draft;
    [Required, MaxLength(500)] public string Description { get; set; } = "";
    [MaxLength(40)] public string SourceModule { get; set; } = "Manual";
    [MaxLength(80)] public string? SourceDocumentType { get; set; }
    [MaxLength(80)] public string? SourceDocumentId { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string? SubmittedByUserId { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string? PostedByUserId { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public int? ReversalOfJournalId { get; set; }
    [Precision(19, 4)] public decimal TotalDebit { get; set; }
    [Precision(19, 4)] public decimal TotalCredit { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

public sealed class FinanceJournalLine
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int JournalId { get; set; }
    public int LineNumber { get; set; }
    public int AccountId { get; set; }
    public int? DetailAccountId { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    [Precision(19, 4)] public decimal Debit { get; set; }
    [Precision(19, 4)] public decimal Credit { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    [Precision(19, 8)] public decimal ExchangeRate { get; set; } = 1m;
    [Precision(19, 4)] public decimal ForeignDebit { get; set; }
    [Precision(19, 4)] public decimal ForeignCredit { get; set; }
    public int? CostCenterId { get; set; }
    public int? ProjectId { get; set; }
    [MaxLength(80)] public string? CounterpartyCode { get; set; }
    [MaxLength(200)] public string? CounterpartyName { get; set; }
    public DateOnly? DueDate { get; set; }
}

public sealed class FinanceAuditEvent
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(80)] public string EntityType { get; set; } = "";
    [Required, MaxLength(80)] public string EntityId { get; set; } = "";
    [Required, MaxLength(40)] public string ActionKey { get; set; } = "";
    [MaxLength(4000)] public string? PreviousValue { get; set; }
    [MaxLength(4000)] public string? NewValue { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceBankAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string BankName { get; set; } = "";
    [Required, MaxLength(160)] public string AccountTitle { get; set; } = "";
    [MaxLength(64)] public string? AccountNumberMasked { get; set; }
    [MaxLength(34)] public string? Iban { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public int GeneralLedgerAccountId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FinancePaymentDocument
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string DocumentNumber { get; set; } = "";
    public FinancePaymentMethod Method { get; set; }
    public FinancePaymentStatus Status { get; set; } = FinancePaymentStatus.Draft;
    public bool IsReceipt { get; set; }
    [Precision(19, 4)] public decimal Amount { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public DateOnly DocumentDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public int? BankAccountId { get; set; }
    public int? CashboxId { get; set; }
    [MaxLength(100)] public string? InstrumentNumber { get; set; }
    [MaxLength(160)] public string CounterpartyName { get; set; } = "";
    [MaxLength(80)] public string? CounterpartyCode { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SettledAtUtc { get; set; }
    public int? JournalId { get; set; }
}

public sealed class FinanceExchangeRate
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
    [Precision(19, 8)] public decimal RateToBase { get; set; }
    [MaxLength(80)] public string Source { get; set; } = "Manual";
    public bool IsApproved { get; set; }
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceBudget
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    public int FiscalPeriodId { get; set; }
    public int Version { get; set; } = 1;
    public bool IsApproved { get; set; }
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    [MaxLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceBudgetLine
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int BudgetId { get; set; }
    public int AccountId { get; set; }
    public int? CostCenterId { get; set; }
    public short PeriodNumber { get; set; }
    [Precision(19, 4)] public decimal BudgetAmount { get; set; }
    [Precision(19, 4)] public decimal? ForecastAmount { get; set; }
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
}

public sealed class FinanceTaxCode
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(24)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    public FinanceTaxKind Kind { get; set; } = FinanceTaxKind.VAT;
    [Precision(9, 6)] public decimal RatePercent { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FinanceFixedAsset
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(40)] public string AssetCode { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(100)] public string? Category { get; set; }
    public int? AssetGroupId { get; set; }
    public int? AssetSubGroupId { get; set; }
    public int? DepreciationTableId { get; set; }
    public int? DetailAccountId { get; set; }
    public int? ProjectId { get; set; }
    public int? AccumulatedDepreciationDetailAccountId { get; set; }
    public int? AccumulatedDepreciationCostCenterId { get; set; }
    public int? AccumulatedDepreciationProjectId { get; set; }
    public int? DepreciationExpenseDetailAccountId { get; set; }
    public int? DepreciationExpenseCostCenterId { get; set; }
    public int? DepreciationExpenseProjectId { get; set; }
    [Precision(9, 4)] public decimal? DepreciationRatePercent { get; set; }    public int? LocationId { get; set; }
    public int? PersonnelId { get; set; }
    public DateOnly? UseDate { get; set; }
    [Precision(9, 2)] public decimal? EffectiveAgeYears { get; set; }
    public int? ConditionCode { get; set; }
    public int? SystemConditionCode { get; set; }
    [Precision(9, 2)] public decimal? CurrentAgeYears { get; set; }
    [MaxLength(40)] public string? PreviousAssetCode { get; set; }
    [MaxLength(255)] public string? PictureReference { get; set; }
    [MaxLength(80)] public string? AssetType { get; set; }
    [MaxLength(80)] public string? SizeDescription { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(120)] public string? Manufacturer { get; set; }
    [MaxLength(120)] public string? InsurancePolicyNumber { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    [MaxLength(120)] public string? ReferenceNumber { get; set; }
    public DateOnly AcquisitionDate { get; set; }
    [Precision(19, 4)] public decimal AcquisitionCost { get; set; }
    [Precision(19, 4)] public decimal ResidualValue { get; set; }
    public int UsefulLifeMonths { get; set; }
    public FinanceDepreciationMethod DepreciationMethod { get; set; } = FinanceDepreciationMethod.StraightLine;
    [Precision(19, 4)] public decimal AccumulatedDepreciation { get; set; }
    public int AssetAccountId { get; set; }
    public int AccumulatedDepreciationAccountId { get; set; }
    public int DepreciationExpenseAccountId { get; set; }
    public int? CostCenterId { get; set; }
    [MaxLength(40)] public string? AssetTag { get; set; }
    [MaxLength(100)] public string? SerialNumber { get; set; }
    [MaxLength(100)] public string? LocationCode { get; set; }
    [MaxLength(80)] public string? AcquisitionDocumentNumber { get; set; }
    [MaxLength(160)] public string? SupplierName { get; set; }
    public FinanceAssetStatus Status { get; set; } = FinanceAssetStatus.Active;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
