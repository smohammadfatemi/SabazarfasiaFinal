using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceBudgetVarianceCalculatorTests
{
    [Fact]
    public void CalculatesExpenseAndRevenueVariancesWithOppositeFavorableDirections()
    {
        var expense = new FinanceAccount { Id = 1, Code = "500", Name = "Utilities", AccountType = FinanceAccountType.Expense, IsActive = true, IsPosting = true };
        var revenue = new FinanceAccount { Id = 2, Code = "400", Name = "Sales", AccountType = FinanceAccountType.Revenue, IsActive = true, IsPosting = true };
        var budgetLines = new[]
        {
            new FinanceBudgetLine { AccountId = 1, PeriodNumber = 1, BudgetAmount = 1_000m, CurrencyCode = "IRR" },
            new FinanceBudgetLine { AccountId = 2, PeriodNumber = 1, BudgetAmount = 1_000m, CurrencyCode = "IRR" }
        };
        var actuals = new[]
        {
            new FinanceBudgetActual(1, null, 1, "IRR", 1_200m),
            new FinanceBudgetActual(2, null, 1, "IRR", 1_200m)
        };

        var rows = FinanceBudgetVarianceCalculator.Calculate(
            budgetLines,
            new Dictionary<int, FinanceAccount> { [1] = expense, [2] = revenue },
            new Dictionary<int, FinanceCostCenter>(),
            actuals);

        Assert.Equal(-200m, rows.Single(x => x.AccountCode == "500").VarianceAmount);
        Assert.False(rows.Single(x => x.AccountCode == "500").IsFavorable);
        Assert.Equal(200m, rows.Single(x => x.AccountCode == "400").VarianceAmount);
        Assert.True(rows.Single(x => x.AccountCode == "400").IsFavorable);
    }

    [Fact]
    public void WholeAccountBudgetAggregatesActualsAcrossAllCostCenters()
    {
        var expense = new FinanceAccount { Id = 1, Code = "500", Name = "Utilities", AccountType = FinanceAccountType.Expense, IsActive = true, IsPosting = true };
        var budgetLines = new[]
        {
            new FinanceBudgetLine { AccountId = 1, CostCenterId = null, PeriodNumber = 2, BudgetAmount = 500m, CurrencyCode = "IRR" }
        };
        var actuals = new[]
        {
            new FinanceBudgetActual(1, 10, 2, "IRR", 200m),
            new FinanceBudgetActual(1, 20, 2, "IRR", 450m)
        };

        var rows = FinanceBudgetVarianceCalculator.Calculate(
            budgetLines,
            new Dictionary<int, FinanceAccount> { [1] = expense },
            new Dictionary<int, FinanceCostCenter>(),
            actuals);

        Assert.Single(rows);
        Assert.Equal(650m, rows[0].ActualAmount);
        Assert.Equal(-150m, rows[0].VarianceAmount);
        Assert.False(rows[0].IsFavorable);
    }
}
