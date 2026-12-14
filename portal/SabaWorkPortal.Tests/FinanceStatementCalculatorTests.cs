using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceStatementCalculatorTests
{
    [Fact]
    public void CalculatesBalanceSheetAndPeriodProfitUsingPostedMovements()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Cash", AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "200", Name = "Payables", AccountType = FinanceAccountType.Liability, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "300", Name = "Equity", AccountType = FinanceAccountType.Equity, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 4, Code = "400", Name = "Revenue", AccountType = FinanceAccountType.Revenue, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 5, Code = "500", Name = "Expense", AccountType = FinanceAccountType.Expense, Nature = FinanceAccountNature.Debit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 6, Code = "600", Name = "Cost of sales", AccountType = FinanceAccountType.CostOfSales, Nature = FinanceAccountNature.Debit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 7, Code = "700", Name = "Header", AccountType = FinanceAccountType.Asset, IsActive = true, IsPosting = false }
        };

        var cumulative = new[]
        {
            new FinanceTrialBalanceMovement(1, 150m, 0m),
            new FinanceTrialBalanceMovement(2, 0m, 50m),
            new FinanceTrialBalanceMovement(3, 0m, 50m),
            new FinanceTrialBalanceMovement(4, 0m, 100m),
            new FinanceTrialBalanceMovement(5, 30m, 0m),
            new FinanceTrialBalanceMovement(6, 20m, 0m)
        };
        var period = new[]
        {
            new FinanceTrialBalanceMovement(4, 0m, 40m),
            new FinanceTrialBalanceMovement(5, 10m, 0m),
            new FinanceTrialBalanceMovement(6, 5m, 0m)
        };

        var result = FinanceStatementCalculator.Calculate(accounts, cumulative, period);

        Assert.Equal(150m, result.TotalAssets);
        Assert.Equal(50m, result.TotalLiabilities);
        Assert.Equal(50m, result.TotalEquity);
        Assert.Equal(40m, result.TotalRevenue);
        Assert.Equal(10m, result.TotalExpenses);
        Assert.Equal(5m, result.TotalCostOfSales);
        Assert.Equal(25m, result.NetProfit);
        Assert.Equal(50m, result.CumulativeNetIncome);
        Assert.Equal(0m, result.BalanceSheetDifference);
        Assert.DoesNotContain(result.BalanceSheetRows, x => x.Code == "700");
    }

    [Fact]
    public void IncludesInactivePostingAccountsWhenTheyHaveHistoricalMovements()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "101", Name = "Historical cash", AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit, IsActive = false, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "201", Name = "Historical payable", AccountType = FinanceAccountType.Liability, Nature = FinanceAccountNature.Credit, IsActive = false, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "700", Name = "Header", AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit, IsActive = false, IsPosting = false }
        };

        var movements = new[]
        {
            new FinanceTrialBalanceMovement(1, 25m, 0m),
            new FinanceTrialBalanceMovement(2, 0m, 25m),
            new FinanceTrialBalanceMovement(3, 500m, 0m)
        };

        var result = FinanceStatementCalculator.Calculate(accounts, movements, []);

        Assert.Equal(25m, result.TotalAssets);
        Assert.Equal(25m, result.TotalLiabilities);
        Assert.Equal(0m, result.BalanceSheetDifference);
        Assert.Contains(result.BalanceSheetRows, x => x.Code == "101");
        Assert.Contains(result.BalanceSheetRows, x => x.Code == "201");
        Assert.DoesNotContain(result.BalanceSheetRows, x => x.Code == "700");
    }

    [Fact]
    public void ReclassifiesAbnormalAssetAndLiabilityBalancesToTheCorrectSide()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Cash", AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "115", Name = "Customer credit balance", AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "212", Name = "Trade payable", AccountType = FinanceAccountType.Liability, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 4, Code = "213", Name = "Supplier debit balance", AccountType = FinanceAccountType.Liability, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 5, Code = "300", Name = "Equity", AccountType = FinanceAccountType.Equity, Nature = FinanceAccountNature.Credit, IsActive = true, IsPosting = true }
        };

        var movements = new[]
        {
            new FinanceTrialBalanceMovement(1, 100m, 0m),
            new FinanceTrialBalanceMovement(2, 0m, 30m),
            new FinanceTrialBalanceMovement(3, 0m, 60m),
            new FinanceTrialBalanceMovement(4, 15m, 0m),
            new FinanceTrialBalanceMovement(5, 0m, 25m)
        };

        var result = FinanceStatementCalculator.Calculate(accounts, movements, []);

        Assert.Equal(115m, result.TotalAssets);
        Assert.Equal(90m, result.TotalLiabilities);
        Assert.Equal(25m, result.TotalEquity);
        Assert.Equal(0m, result.BalanceSheetDifference);
        Assert.Contains(result.BalanceSheetRows, x => x.Code == "115" && x.AccountType == FinanceAccountType.Liability && x.Amount == 30m);
        Assert.Contains(result.BalanceSheetRows, x => x.Code == "213" && x.AccountType == FinanceAccountType.Asset && x.Amount == 15m);
    }

    [Fact]
    public void KeepsRevenueAndExpenseBalancesOnTheirCorrectSides()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "400", Name = "Revenue", AccountType = FinanceAccountType.Revenue, IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "500", Name = "Expense", AccountType = FinanceAccountType.Expense, IsActive = true, IsPosting = true }
        };

        var result = FinanceStatementCalculator.Calculate(
            accounts,
            [new FinanceTrialBalanceMovement(1, 0m, 100m), new FinanceTrialBalanceMovement(2, 30m, 0m)],
            [new FinanceTrialBalanceMovement(1, 0m, 25m), new FinanceTrialBalanceMovement(2, 8m, 0m)]);

        Assert.Equal(25m, result.IncomeRows.Single(x => x.AccountType == FinanceAccountType.Revenue).Amount);
        Assert.Equal(8m, result.IncomeRows.Single(x => x.AccountType == FinanceAccountType.Expense).Amount);
        Assert.Equal(17m, result.NetProfit);
    }
}
