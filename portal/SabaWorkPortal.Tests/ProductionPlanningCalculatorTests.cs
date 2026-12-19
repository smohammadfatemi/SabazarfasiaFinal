using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProductionPlanningCalculatorTests
{
    [Fact]
    public void MpsUsesAvailableFinishedGoodsBeforeCreatingPlannedProduction()
    {
        var demands = new[] { new PlanningDemandInput(1, 100, 20m, 0m, DateTime.UtcNow.AddDays(2), 1) };
        var boms = new[] { new PlanningBomInput(10, 100, 1m, Array.Empty<PlanningBomComponentInput>()) };
        var stock = new[] { new PlanningStockInput(100, 7m, 2m) };

        var result = ProductionPlanningCalculator.Calculate(demands, boms, stock);

        Assert.Equal(15m, result.Lines.Single().PlannedQuantity);
        Assert.Equal(5m, result.Lines.Single().AvailableFinishedQuantity);
        Assert.Equal(0m, result.TotalShortage);
    }

    [Fact]
    public void MpsSubtractsPreviouslyApprovedDemandQuantity()
    {
        var demands = new[] { new PlanningDemandInput(1, 100, 20m, 4m, DateTime.UtcNow.AddDays(2), 1) };
        var boms = new[] { new PlanningBomInput(10, 100, 1m, Array.Empty<PlanningBomComponentInput>()) };
        var stock = new[] { new PlanningStockInput(100, 7m, 2m) };

        var result = ProductionPlanningCalculator.Calculate(demands, boms, stock);

        Assert.Equal(11m, result.Lines.Single().PlannedQuantity);
        Assert.Equal(5m, result.Lines.Single().AvailableFinishedQuantity);
    }

    [Fact]
    public void MrpExplodesBomAndSubtractsReleasedAvailableStock()
    {
        var demands = new[] { new PlanningDemandInput(1, 100, 10m, 0m, DateTime.UtcNow.AddDays(2), 1) };
        var boms = new[] { new PlanningBomInput(10, 100, 1m, new[] { new PlanningBomComponentInput(200, 2m, 5m) }) };
        var stock = new[] { new PlanningStockInput(200, 5m, 1m) };

        var result = ProductionPlanningCalculator.Calculate(demands, boms, stock);

        var requirement = Assert.Single(result.Materials);
        Assert.Equal(21m, requirement.GrossRequirement);
        Assert.Equal(4m, requirement.AvailableQuantity);
        Assert.Equal(17m, requirement.NetRequirement);
        Assert.Equal(1m, requirement.ScrapAllowanceQuantity);
    }

    [Fact]
    public void MrpRecursivelyExplodesMultilevelBom()
    {
        var demands = new[] { new PlanningDemandInput(1, 100, 3m, 0m, DateTime.UtcNow.AddDays(2), 1) };
        var boms = new[]
        {
            new PlanningBomInput(10, 100, 1m, new[] { new PlanningBomComponentInput(200, 2m, 0m) }),
            new PlanningBomInput(20, 200, 1m, new[] { new PlanningBomComponentInput(300, 4m, 0m) })
        };

        var result = ProductionPlanningCalculator.Calculate(demands, boms, Array.Empty<PlanningStockInput>());

        Assert.Equal(2, result.Materials.Count);
        Assert.Equal(6m, result.Materials.Single(x => x.ComponentItemId == 200).GrossRequirement);
        Assert.Equal(24m, result.Materials.Single(x => x.ComponentItemId == 300).GrossRequirement);
        Assert.Equal(2, result.Materials.Single(x => x.ComponentItemId == 300).Level);
    }

    [Fact]
    public void MrpStopsOnBomCycles()
    {
        var demands = new[] { new PlanningDemandInput(1, 100, 1m, 0m, DateTime.UtcNow.AddDays(2), 1) };
        var boms = new[]
        {
            new PlanningBomInput(10, 100, 1m, new[] { new PlanningBomComponentInput(200, 1m, 0m) }),
            new PlanningBomInput(20, 200, 1m, new[] { new PlanningBomComponentInput(100, 1m, 0m) })
        };

        Assert.Throws<InvalidOperationException>(() =>
            ProductionPlanningCalculator.Calculate(demands, boms, Array.Empty<PlanningStockInput>()));
    }

    [Fact]
    public void DemandsAreAllocatedByDueDateThenPriority()
    {
        var demands = new[]
        {
            new PlanningDemandInput(2, 100, 5m, 0m, DateTime.UtcNow.AddDays(4), 1),
            new PlanningDemandInput(1, 100, 5m, 0m, DateTime.UtcNow.AddDays(1), 5)
        };
        var boms = new[] { new PlanningBomInput(10, 100, 1m, Array.Empty<PlanningBomComponentInput>()) };
        var stock = new[] { new PlanningStockInput(100, 5m, 0m) };

        var result = ProductionPlanningCalculator.Calculate(demands, boms, stock);

        Assert.Equal(1, result.Lines[0].DemandId);
        Assert.Equal(5m, result.Lines[0].AvailableFinishedQuantity);
        Assert.Equal(0m, result.Lines[1].AvailableFinishedQuantity);
    }
}
