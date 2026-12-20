using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

/// <summary>
/// Selects the approved bill of materials that was effective when a planning horizon began.
/// A later revision must never be retroactively applied to an earlier production plan.
/// </summary>
public static class ManufacturingBomEffectiveSelector
{
    public static IReadOnlyList<ManufacturingBom> SelectForDate(
        IEnumerable<ManufacturingBom> boms,
        DateTime effectiveAtUtc)
    {
        ArgumentNullException.ThrowIfNull(boms);

        return boms
            .Where(bom => bom.Status == ManufacturingBomStatus.Approved &&
                          bom.ApprovedAtUtc.HasValue &&
                          bom.EffectiveFromUtc <= effectiveAtUtc)
            .GroupBy(bom => bom.ProductItemId)
            .Select(group => group
                .OrderByDescending(bom => bom.EffectiveFromUtc)
                .ThenByDescending(bom => bom.Id)
                .First())
            .OrderBy(bom => bom.ProductItemId)
            .ToArray();
    }
}
