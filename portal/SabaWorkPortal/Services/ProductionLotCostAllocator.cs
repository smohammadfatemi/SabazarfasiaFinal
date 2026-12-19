using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ProductionCostSource(
    string SourceType, long SourceId, ProductionCostCategory Category,
    string CurrencyCode, decimal Amount, string Description);

public sealed record ProductionCostOutputTarget(long FinishedLotId, decimal Quantity, bool IsReleased);

public sealed record ProductionLotCostAllocation(
    long FinishedLotId, string SourceType, long SourceId, ProductionCostCategory Category,
    string CurrencyCode, decimal AllocatedAmount, decimal OutputQuantity, decimal UnitCost, string Description);

public sealed record ProductionCostAllocationResult(
    IReadOnlyList<ProductionLotCostAllocation> Allocations,
    IReadOnlyDictionary<string, decimal> TotalCostByCurrency,
    IReadOnlyDictionary<string, decimal> AllocatedCostByCurrency,
    IReadOnlyDictionary<string, decimal> WorkInProcessCostByCurrency);

/// <summary>
/// Allocates immutable source-cost snapshots to released finished lots and preserves source lineage.
/// Costs attributable to unreleased output remain explicitly in WIP.
/// </summary>
public static class ProductionLotCostAllocator
{
    public static ProductionCostAllocationResult Allocate(
        IReadOnlyCollection<ProductionCostSource> sources,
        IReadOnlyCollection<ProductionCostOutputTarget> outputs)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(outputs);

        if (sources.Any(x => string.IsNullOrWhiteSpace(x.SourceType) || x.SourceId <= 0 ||
            !Enum.IsDefined(x.Category) || x.Amount < 0 || !IsCurrency(x.CurrencyCode)))
            throw new ArgumentException("اطلاعات منبع هزینه نامعتبر است.", nameof(sources));
        if (sources.GroupBy(x => (x.SourceType.Trim(), x.SourceId)).Any(g => g.Count() > 1))
            throw new ArgumentException("منبع هزینه تکراری است.", nameof(sources));
        if (outputs.Any(x => x.FinishedLotId <= 0 || x.Quantity <= 0))
            throw new ArgumentException("مقدار یا شناسه بچ محصول نامعتبر است.", nameof(outputs));
        if (outputs.GroupBy(x => x.FinishedLotId).Any(g => g.Count() > 1))
            throw new ArgumentException("بچ محصول در خروجی تکرار شده است.", nameof(outputs));

        var orderedOutputs = outputs.OrderBy(x => x.FinishedLotId).ToArray();
        var totalByCurrency = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var allocatedByCurrency = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var wipByCurrency = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var allocations = new List<ProductionLotCostAllocation>();

        foreach (var currencyGroup in sources.GroupBy(x => x.CurrencyCode.Trim().ToUpperInvariant()))
        {
            var currency = currencyGroup.Key;
            var total = currencyGroup.Sum(x => x.Amount);
            totalByCurrency[currency] = total;
            var allocated = 0m;
            var wip = 0m;
            var totalOutputQuantity = orderedOutputs.Sum(x => x.Quantity);

            foreach (var source in currencyGroup.OrderBy(x => x.SourceType, StringComparer.Ordinal).ThenBy(x => x.SourceId))
            {
                if (totalOutputQuantity <= 0m)
                {
                    wip += source.Amount;
                    continue;
                }

                var sourceAllocated = 0m;
                for (var index = 0; index < orderedOutputs.Length; index++)
                {
                    var output = orderedOutputs[index];
                    var amount = index == orderedOutputs.Length - 1
                        ? decimal.Round(source.Amount - sourceAllocated, 2, MidpointRounding.AwayFromZero)
                        : decimal.Round(source.Amount * output.Quantity / totalOutputQuantity, 2, MidpointRounding.AwayFromZero);
                    sourceAllocated += amount;

                    if (!output.IsReleased)
                    {
                        wip += amount;
                        continue;
                    }

                    allocations.Add(new ProductionLotCostAllocation(
                        output.FinishedLotId, source.SourceType.Trim(), source.SourceId, source.Category,
                        currency, amount, output.Quantity,
                        decimal.Round(amount / output.Quantity, 6, MidpointRounding.AwayFromZero), source.Description));
                    allocated += amount;
                }
            }

            allocatedByCurrency[currency] = allocated;
            wipByCurrency[currency] = wip;
            if (allocated + wip != total)
                throw new InvalidOperationException("جمع تخصیص و کالای در جریان ساخت با کل هزینه برابر نیست.");
        }

        return new ProductionCostAllocationResult(allocations, totalByCurrency, allocatedByCurrency, wipByCurrency);
    }

    private static bool IsCurrency(string? value) =>
        value is { Length: 3 } && value.All(char.IsAsciiLetter);
}