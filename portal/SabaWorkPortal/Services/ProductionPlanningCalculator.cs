using System;
using System.Collections.Generic;
using System.Linq;

namespace SabaWorkPortal.Services;

public static class ProductionPlanningCalculator
{
    public static PlanningCalculationResult Calculate(
        IReadOnlyList<PlanningDemandInput> demands,
        IReadOnlyList<PlanningBomInput> boms,
        IReadOnlyList<PlanningStockInput> stock)
    {
        var stockByItem = stock.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => Math.Max(0m, g.Sum(x => x.QuantityOnHand - x.ReservedQuantity)));
        var bomByProduct = boms.GroupBy(x => x.ProductItemId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.BomId).First());
        var lines = new List<PlanningLineResult>();
        var materials = new List<MaterialRequirementResult>();

        foreach (var demand in demands.OrderBy(x => x.DueAtUtc).ThenBy(x => x.Priority).ThenBy(x => x.DemandId))
        {
            var onHand = stockByItem.GetValueOrDefault(demand.ProductItemId);
            var availableFinished = Math.Max(0m, onHand);
            var outstanding = Math.Max(0m, demand.Quantity - demand.AlreadyPlannedQuantity);
            var planned = Math.Max(0m, outstanding - availableFinished);
            stockByItem[demand.ProductItemId] = Math.Max(0m, onHand - outstanding);
            if (!bomByProduct.TryGetValue(demand.ProductItemId, out var bom))
                throw new InvalidOperationException("Invalid or incomplete BOM configuration. Review approved BOM and component quantities.");

            var line = new PlanningLineResult(demand.DemandId, demand.ProductItemId, bom.BomId,
                demand.Quantity, planned, Math.Min(outstanding, availableFinished),
                Math.Max(0m, outstanding - planned - availableFinished), demand.DueAtUtc, demand.Priority);
            lines.Add(line);
            if (planned > 0m)
                Explode(demand.DemandId, demand.ProductItemId, planned, demand.DueAtUtc,
                    bomByProduct, stockByItem, new HashSet<int>(), materials, 1);
        }

        return new PlanningCalculationResult(lines, materials,
            demands.Sum(x => x.Quantity), lines.Sum(x => x.PlannedQuantity),
            materials.Sum(x => x.NetRequirement));
    }

    private static void Explode(long demandId, int parentProductId, decimal parentQuantity, DateTime requiredAtUtc,
        IReadOnlyDictionary<int, PlanningBomInput> bomByProduct, IDictionary<int, decimal> stockByItem,
        ISet<int> path, ICollection<MaterialRequirementResult> materials, int level)
    {
        if (level > 12) throw new InvalidOperationException("Invalid or incomplete BOM configuration. Review approved BOM and component quantities.");
        if (!path.Add(parentProductId))
            throw new InvalidOperationException("Invalid or incomplete BOM configuration. Review approved BOM and component quantities.");
        try
        {
            var bom = bomByProduct[parentProductId];
            if (bom.OutputQuantity <= 0m)
                throw new InvalidOperationException("Invalid or incomplete BOM configuration. Review approved BOM and component quantities.");
            foreach (var component in bom.Components)
            {
                if (component.QuantityPerOutput <= 0m || component.ScrapAllowancePercent < 0m || component.ScrapAllowancePercent > 100m)
                    throw new InvalidOperationException("Invalid or incomplete BOM configuration. Review approved BOM and component quantities.");
                var baseGross = parentQuantity * component.QuantityPerOutput / bom.OutputQuantity;
                var scrap = baseGross * component.ScrapAllowancePercent / 100m;
                var gross = baseGross + scrap;
                var available = stockByItem.TryGetValue(component.ComponentItemId, out var currentAvailable) ? currentAvailable : 0m;
                var consumed = Math.Min(available, gross);
                stockByItem[component.ComponentItemId] = Math.Max(0m, available - consumed);
                var net = Math.Max(0m, gross - consumed);
                materials.Add(new MaterialRequirementResult(demandId, parentProductId, component.ComponentItemId,
                    bom.BomId, level, gross, available, net, scrap, requiredAtUtc));
                if (net > 0m && bomByProduct.ContainsKey(component.ComponentItemId))
                    Explode(demandId, component.ComponentItemId, net, requiredAtUtc, bomByProduct,
                        stockByItem, path, materials, level + 1);
            }
        }
        finally { path.Remove(parentProductId); }
    }
}

public sealed record PlanningDemandInput(long DemandId, int ProductItemId, decimal Quantity,
    decimal AlreadyPlannedQuantity, DateTime DueAtUtc, int Priority);
public sealed record PlanningBomInput(int BomId, int ProductItemId, decimal OutputQuantity,
    IReadOnlyList<PlanningBomComponentInput> Components);
public sealed record PlanningBomComponentInput(int ComponentItemId, decimal QuantityPerOutput, decimal ScrapAllowancePercent);
public sealed record PlanningStockInput(int ItemId, decimal QuantityOnHand, decimal ReservedQuantity);
public sealed record PlanningLineResult(long DemandId, int ProductItemId, int BomId, decimal DemandQuantity,
    decimal PlannedQuantity, decimal AvailableFinishedQuantity, decimal UnplannedQuantity, DateTime DueAtUtc, int Priority);
public sealed record MaterialRequirementResult(long DemandId, int ParentProductItemId, int ComponentItemId, int BomId,
    int Level, decimal GrossRequirement, decimal AvailableQuantity, decimal NetRequirement,
    decimal ScrapAllowanceQuantity, DateTime RequiredAtUtc);
public sealed record PlanningCalculationResult(IReadOnlyList<PlanningLineResult> Lines,
    IReadOnlyList<MaterialRequirementResult> Materials, decimal TotalDemand, decimal TotalPlanned, decimal TotalShortage);
