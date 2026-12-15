using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum FinanceAnalysisRole
{
    CurrentAsset = 1, Inventory = 2, CashEquivalent = 3, CurrentLiability = 4,
    TotalAsset = 5, TotalLiability = 6, Equity = 7, NetSales = 8,
    CostOfGoodsSold = 9, GrossProfit = 10, OperatingProfit = 11, NetProfit = 12,
    InterestExpense = 13, Receivables = 14, FixedAssets = 15, Payables = 16,
    CreditSales = 17, CreditPurchases = 18, MarketCapitalization = 19,
    EarningsAttributableToOwners = 20, DividendsDeclared = 21, OperatingExpenses = 22,
    RetainedEarnings = 23, DepreciationAndAmortization = 24, IncomeTaxExpense = 25, InterestBearingDebt = 26, CashFlowOperating = 27, CashFlowInvesting = 28,
    CashFlowFinancing = 29, CapitalExpenditure = 30, InputTax = 31,
    PayablesControl = 32, InventoryControl = 33, OperatingExpensesControl = 34, InputTaxControl = 35
}

public sealed class FinanceAccountAnalysisMapping
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int AccountId { get; set; }
    public FinanceAnalysisRole Role { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string? UpdatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
