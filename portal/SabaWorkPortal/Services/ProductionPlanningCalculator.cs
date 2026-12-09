using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ProductionMaterialRequirement(int MaterialItemId, decimal NetQuantity, decimal ScrapQuantity, decimal TotalQuantity);

/// <summary>Pure calculations shared by production planning and its automated tests.</summary>
public static class ProductionPlanningCalculator
{
    public static IReadOnlyList<ProductionMaterialRequirement> CalculateRequirements(
        IEnumerable<ProductionBomLine> lines, decimal plannedGoodQuantity)
    {
        if (plannedGoodQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(plannedGoodQuantity), "Planned quantity must be greater than zero.");

        var source = lines?.ToList() ?? throw new ArgumentNullException(nameof(lines));
        if (source.Count == 0)
            throw new InvalidOperationException("A production BOM must contain at least one material line.");

        if (source.Any(x => x.MaterialItemId <= 0 || x.QuantityPerUnit <= 0 ||
                            x.ScrapAllowancePercent < 0 || x.ScrapAllowancePercent > 100))
            throw new InvalidOperationException("BOM lines require a valid material, positive quantity and scrap allowance between 0 and 100 percent.");

        return source.GroupBy(x => x.MaterialItemId)
            .Select(g =>
            {
                var net = g.Sum(x => x.QuantityPerUnit) * plannedGoodQuantity;
                var scrap = g.Sum(x => x.QuantityPerUnit * x.ScrapAllowancePercent / 100m) * plannedGoodQuantity;
                return new ProductionMaterialRequirement(g.Key, net, scrap, net + scrap);
            })
            .OrderBy(x => x.MaterialItemId)
            .ToArray();
    }
}
