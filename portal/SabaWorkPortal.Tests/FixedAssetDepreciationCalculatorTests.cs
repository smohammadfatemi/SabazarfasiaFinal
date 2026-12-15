using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FixedAssetDepreciationCalculatorTests
{
    [Fact]
    public void StraightLine_ReturnsMonthlyDepreciableAmount()
    {
        var result = FixedAssetDepreciationCalculator.CalculateMonthly(
            120m, 12m, 0m, 12, FinanceDepreciationMethod.StraightLine);

        Assert.Equal(9m, result);
    }

    [Fact]
    public void DecliningBalance_UsesDoubleDecliningMonthlyRate()
    {
        var result = FixedAssetDepreciationCalculator.CalculateMonthly(
            120m, 12m, 0m, 12, FinanceDepreciationMethod.DecliningBalance);

        Assert.Equal(20m, result);
    }

    [Fact]
    public void Depreciation_IsCappedAtRemainingDepreciableValue()
    {
        var result = FixedAssetDepreciationCalculator.CalculateMonthly(
            120m, 12m, 103m, 1, FinanceDepreciationMethod.DecliningBalance);

        Assert.Equal(5m, result);
    }

    [Fact]
    public void FullyDepreciatedAsset_ReturnsZero()
    {
        var result = FixedAssetDepreciationCalculator.CalculateMonthly(
            120m, 12m, 108m, 12, FinanceDepreciationMethod.StraightLine);

        Assert.Equal(0m, result);
    }

    [Fact]
    public void UnitsOfProduction_IsRejectedUntilProductionDataExists()
    {
        Assert.Throws<NotSupportedException>(() =>
            FixedAssetDepreciationCalculator.CalculateMonthly(
                120m, 12m, 0m, 12, FinanceDepreciationMethod.UnitsOfProduction));
    }

    [Theory]
    [InlineData(0, 0, 0, 12)]
    [InlineData(120, 120, 0, 12)]
    [InlineData(120, 12, 109, 12)]
    [InlineData(120, 12, 0, 0)]
    public void InvalidAssetDepreciationInputs_AreRejected(
        decimal cost, decimal residual, decimal accumulated, int usefulLifeMonths)
    {
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() =>
            FixedAssetDepreciationCalculator.CalculateMonthly(
                cost, residual, accumulated, usefulLifeMonths, FinanceDepreciationMethod.StraightLine));
    }
}
