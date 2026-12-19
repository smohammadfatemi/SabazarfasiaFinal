using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProductionLotCostAllocatorTests
{
    [Fact]
    public void Allocate_PreservesSourceLineage_AndReconcilesRoundedAmounts()
    {
        var sources = new[]
        {
            new ProductionCostSource("MaterialIssue", 11, ProductionCostCategory.Material, "IRR", 100.01m, "ÙˆØ±Ù‚"),
            new ProductionCostSource("OperationCost", 21, ProductionCostCategory.Labor, "IRR", 50m, "Ø¯Ø³ØªÙ…Ø²Ø¯")
        };
        var outputs = new[]
        {
            new ProductionCostOutputTarget(101, 2m, true),
            new ProductionCostOutputTarget(102, 1m, true)
        };

        var result = ProductionLotCostAllocator.Allocate(sources, outputs);

        Assert.Equal(4, result.Allocations.Count);
        Assert.Equal(150.01m, result.TotalCostByCurrency["IRR"]);
        Assert.Equal(150.01m, result.AllocatedCostByCurrency["IRR"]);
        Assert.Equal(0m, result.WorkInProcessCostByCurrency["IRR"]);
        Assert.Equal(2, result.Allocations.Select(x => x.SourceId).Distinct().Count());
        Assert.Equal(150.01m, result.Allocations.Sum(x => x.AllocatedAmount));
    }

    [Fact]
    public void Allocate_KeepsCostForUnreleasedOutputInWorkInProcess()
    {
        var result = ProductionLotCostAllocator.Allocate(
            [new ProductionCostSource("MaterialIssue", 11, ProductionCostCategory.Material, "IRR", 120m, "Ù…ÙˆØ§Ø¯")],
            [new ProductionCostOutputTarget(101, 3m, true), new ProductionCostOutputTarget(102, 2m, false)]);

        Assert.Single(result.Allocations);
        Assert.Equal(72m, result.AllocatedCostByCurrency["IRR"]);
        Assert.Equal(48m, result.WorkInProcessCostByCurrency["IRR"]);
        Assert.DoesNotContain(result.Allocations, x => x.FinishedLotId == 102);
    }

    [Fact]
    public void Allocate_WithNoOutput_KeepsEntireCostInWorkInProcess()
    {
        var result = ProductionLotCostAllocator.Allocate(
            [new ProductionCostSource("OperationCost", 21, ProductionCostCategory.Machine, "IRR", 75m, "Ù…Ø§Ø´ÛŒÙ†")],
            []);

        Assert.Empty(result.Allocations);
        Assert.Equal(75m, result.WorkInProcessCostByCurrency["IRR"]);
    }

    [Fact]
    public void Allocate_SeparatesCurrencies()
    {
        var result = ProductionLotCostAllocator.Allocate(
        [
            new ProductionCostSource("MaterialIssue", 11, ProductionCostCategory.Material, "IRR", 100m, "Ù…ÙˆØ§Ø¯"),
            new ProductionCostSource("OperationCost", 21, ProductionCostCategory.Labor, "EUR", 10m, "Ú©Ø§Ø±")
        ],
        [new ProductionCostOutputTarget(101, 1m, true)]);

        Assert.Equal(100m, result.AllocatedCostByCurrency["IRR"]);
        Assert.Equal(10m, result.AllocatedCostByCurrency["EUR"]);
    }

    [Fact]
    public void Allocate_RejectsDuplicateSourceAndOutputIds()
    {
        var source = new ProductionCostSource("MaterialIssue", 11, ProductionCostCategory.Material, "IRR", 10m, "Ù…ÙˆØ§Ø¯");
        Assert.Throws<ArgumentException>(() => ProductionLotCostAllocator.Allocate([source, source], []));
        Assert.Throws<ArgumentException>(() => ProductionLotCostAllocator.Allocate([], [
            new ProductionCostOutputTarget(101, 1m, true),
            new ProductionCostOutputTarget(101, 2m, true)]));
    }

    [Fact]
    public void Allocate_LargestRemainderNeverCreatesNegativeCent()
    {
        var result = ProductionLotCostAllocator.Allocate(
            [new ProductionCostSource("MaterialIssue", 12, ProductionCostCategory.Material, "IRR", 0.02m, "Ù…ÙˆØ§Ø¯")],
            [
                new ProductionCostOutputTarget(101, 1m, true),
                new ProductionCostOutputTarget(102, 1m, true),
                new ProductionCostOutputTarget(103, 1m, true),
                new ProductionCostOutputTarget(104, 1m, true)
            ]);

        Assert.Equal(0.02m, result.AllocatedCostByCurrency["IRR"]);
        Assert.Equal(0m, result.WorkInProcessCostByCurrency["IRR"]);
        Assert.All(result.Allocations, x => Assert.True(x.AllocatedAmount >= 0m));
        Assert.Equal(0.02m, result.Allocations.Sum(x => x.AllocatedAmount));
    }}

