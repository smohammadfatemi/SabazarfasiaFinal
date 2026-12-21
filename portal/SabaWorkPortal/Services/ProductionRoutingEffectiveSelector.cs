using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

/// <summary>
/// Filters manufacturing route operations to the version valid at the planning horizon start.
/// Routes introduced later in the horizon must not be double-counted against earlier production.
/// </summary>
public static class ProductionRoutingEffectiveSelector
{
    public static IReadOnlyList<ProductionRoutingOperation> SelectForDate(
        IEnumerable<ProductionRoutingOperation> operations,
        DateTime effectiveAtUtc)
    {
        ArgumentNullException.ThrowIfNull(operations);

        return operations
            .Where(operation => operation.IsActive &&
                                operation.EffectiveFromUtc <= effectiveAtUtc &&
                                (!operation.EffectiveToUtc.HasValue ||
                                 operation.EffectiveToUtc.Value >= effectiveAtUtc))
            .OrderBy(operation => operation.ProductItemId)
            .ThenBy(operation => operation.Sequence)
            .ThenBy(operation => operation.Id)
            .ToArray();
    }
}
