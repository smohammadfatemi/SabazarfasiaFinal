using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceTrialBalanceCalculatorTests
{
    [Fact]
    public void NetsDebitAndCreditMovementsPerAccount()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Cash", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "200", Name = "Payable", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "300", Name = "Equity", IsActive = true, IsPosting = true }
        };
        var movements = new[]
        {
            new FinanceTrialBalanceMovement(1, 150m, 20m),
            new FinanceTrialBalanceMovement(2, 0m, 130m)
        };
        var rows = FinanceTrialBalanceCalculator.Calculate(accounts, movements);

        Assert.Equal(130m, rows[0].DebitBalance);
        Assert.Equal(0m, rows[0].CreditBalance);
        Assert.Equal(0m, rows[1].DebitBalance);
        Assert.Equal(130m, rows[1].CreditBalance);
        Assert.Equal(150m, rows.Sum(x => x.PeriodDebit));
        Assert.Equal(150m, rows.Sum(x => x.PeriodCredit));
    }

    [Fact]
    public void IncludesOpeningBalancesWhenCalculatingClosingTrialBalance()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Cash", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "200", Name = "Payable", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "300", Name = "Equity", IsActive = true, IsPosting = true }
        };
        var opening = new[]
        {
            new FinanceTrialBalanceMovement(1, 1_000m, 100m),
            new FinanceTrialBalanceMovement(2, 0m, 600m),
            new FinanceTrialBalanceMovement(3, 0m, 300m)
        };
        var period = new[]
        {
            new FinanceTrialBalanceMovement(1, 250m, 50m),
            new FinanceTrialBalanceMovement(2, 0m, 200m)
        };

        var rows = FinanceTrialBalanceCalculator.Calculate(accounts, opening, period);

        Assert.Equal(900m, rows[0].OpeningDebitBalance);
        Assert.Equal(0m, rows[0].OpeningCreditBalance);
        Assert.Equal(250m, rows[0].PeriodDebit);
        Assert.Equal(50m, rows[0].PeriodCredit);
        Assert.Equal(1_100m, rows[0].DebitBalance);
        Assert.Equal(0m, rows[0].CreditBalance);

        Assert.Equal(0m, rows[1].OpeningDebitBalance);
        Assert.Equal(600m, rows[1].OpeningCreditBalance);
        Assert.Equal(200m, rows[1].PeriodCredit);
        Assert.Equal(0m, rows[1].DebitBalance);
        Assert.Equal(800m, rows[1].CreditBalance);

        Assert.Equal(rows.Sum(x => x.OpeningDebitBalance), rows.Sum(x => x.OpeningCreditBalance));
        Assert.Equal(rows.Sum(x => x.PeriodDebit), rows.Sum(x => x.PeriodCredit));
        Assert.Equal(rows.Sum(x => x.DebitBalance), rows.Sum(x => x.CreditBalance));
    }

    [Fact]
    public void ExcludesInactiveAndNonPostingAccounts()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Posting", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "110", Name = "Header", IsActive = true, IsPosting = false },
            new FinanceAccount { Id = 3, Code = "120", Name = "Inactive", IsActive = false, IsPosting = true }
        };
        var rows = FinanceTrialBalanceCalculator.Calculate(accounts, []);

        Assert.Single(rows);
        Assert.Equal(1, rows[0].AccountId);
    }
    [Fact]
    public void IncludesInactivePostingAccountsWhenTheyHaveHistoricalMovements()
    {
        var accounts = new[]
        {
            new FinanceAccount { Id = 1, Code = "100", Name = "Active", IsActive = true, IsPosting = true },
            new FinanceAccount { Id = 2, Code = "120", Name = "Inactive with balance", IsActive = false, IsPosting = true },
            new FinanceAccount { Id = 3, Code = "130", Name = "Inactive without balance", IsActive = false, IsPosting = true },
            new FinanceAccount { Id = 4, Code = "140", Name = "Header", IsActive = true, IsPosting = false }
        };
        var opening = new[]
        {
            new FinanceTrialBalanceMovement(1, 100m, 0m),
            new FinanceTrialBalanceMovement(2, 0m, 100m)
        };

        var rows = FinanceTrialBalanceCalculator.Calculate(accounts, opening, []);

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, x => x.AccountId == 2 && x.CreditBalance == 100m);
        Assert.DoesNotContain(rows, x => x.AccountId == 3);
        Assert.DoesNotContain(rows, x => x.AccountId == 4);
        Assert.Equal(rows.Sum(x => x.DebitBalance), rows.Sum(x => x.CreditBalance));
    }

}
