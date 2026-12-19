using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceBankStatementValidatorTests
{
    [Fact]
    public void Validate_AcceptsBalancedStatementAndRunningBalances()
    {
        var result = FinanceBankStatementValidator.Validate(
            1000m, 1125m,
            [
                new(1, 0m, 200m, 1200m),
                new(2, 75m, 0m, 1125m)
            ]);
        Assert.True(result.IsValid);
        Assert.True(result.IsBalanced);
        Assert.Equal(1125m, result.CalculatedClosingBalance);
    }

    [Fact]
    public void Validate_RejectsClosingBalanceMismatch()
    {
        var result = FinanceBankStatementValidator.Validate(
            100m, 120m, [new(1, 0m, 10m, null)]);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.Contains("مانده پایانی"));
    }

    [Fact]
    public void Validate_RejectsNegativeAndSimultaneousDebitCredit()
    {
        var result = FinanceBankStatementValidator.Validate(
            0m, 0m,
            [new(1, -1m, 0m, null), new(2, 2m, 3m, null)]);
        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count(x => x.Contains("منفی") || x.Contains("هم‌زمان")));
    }

    [Fact]
    public void Validate_RejectsDuplicateLineNumbersAndZeroAmounts()
    {
        var result = FinanceBankStatementValidator.Validate(
            0m, 0m,
            [new(1, 0m, 0m, null), new(1, 0m, 0m, null)]);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.Contains("تکراری"));
        Assert.Equal(2, result.Errors.Count(x => x.Contains("فاقد مبلغ")));
    }

    [Fact]
    public void Validate_RejectsIncorrectIntermediateRunningBalance()
    {
        var result = FinanceBankStatementValidator.Validate(
            500m, 510m, [new(1, 0m, 10m, 999m)]);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.Contains("مانده جاری"));
    }
}
