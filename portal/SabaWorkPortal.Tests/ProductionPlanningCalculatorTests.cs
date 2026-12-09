using Xunit;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Tests;

public sealed class ProductionPlanningCalculatorTests
{
    [Fact]
    public void CalculatesNetAndAllowedScrapPerMaterial()
    {
        var lines = new[]
        {
            new ProductionBomLine { MaterialItemId = 10, QuantityPerUnit = 2.5m, ScrapAllowancePercent = 4m },
            new ProductionBomLine { MaterialItemId = 11, QuantityPerUnit = 1m, ScrapAllowancePercent = 0m }
        };

        var result = ProductionPlanningCalculator.CalculateRequirements(lines, 100m);

        Assert.Equal(2, result.Count);
        Assert.Equal(new ProductionMaterialRequirement(10, 250m, 10m, 260m), result[0]);
        Assert.Equal(new ProductionMaterialRequirement(11, 100m, 0m, 100m), result[1]);
    }

    [Fact]
    public void CombinesRepeatedMaterialLinesBeforePlanning()
    {
        var lines = new[]
        {
            new ProductionBomLine { MaterialItemId = 5, QuantityPerUnit = 1m, ScrapAllowancePercent = 2m },
            new ProductionBomLine { MaterialItemId = 5, QuantityPerUnit = 3m, ScrapAllowancePercent = 2m }
        };

        var result = Assert.Single(ProductionPlanningCalculator.CalculateRequirements(lines, 10m));

        Assert.Equal(40m, result.NetQuantity);
        Assert.Equal(0.8m, result.ScrapQuantity);
        Assert.Equal(40.8m, result.TotalQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveProductionQuantity(decimal quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionPlanningCalculator.CalculateRequirements(
                [new ProductionBomLine { MaterialItemId = 1, QuantityPerUnit = 1m }], quantity));
    }

    [Fact]
    public void RejectsEmptyBom()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ProductionPlanningCalculator.CalculateRequirements([], 1m));
    }

    [Fact]
    public void RejectsInvalidScrapAllowance()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ProductionPlanningCalculator.CalculateRequirements(
                [new ProductionBomLine { MaterialItemId = 1, QuantityPerUnit = 1m, ScrapAllowancePercent = 101m }], 1m));
    }
}
