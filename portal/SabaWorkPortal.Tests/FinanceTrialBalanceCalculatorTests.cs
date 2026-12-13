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
            new FinanceAccount { Id = 2, Code = "200", Name = "Payable", IsActive = true, IsPosting = true }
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
}