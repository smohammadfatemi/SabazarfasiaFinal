using Microsoft.EntityFrameworkCore;

public static class UmiMomBomExplosionCalculator
{
    public static async Task<bool> ExplodeAsync(UmiMomDbContext db, Guid projectId,
        UmiMomEngineeringBom bom, decimal requiredOutput, DateOnly effectiveAt,
        IReadOnlyDictionary<Guid, UmiMomEngineeringItem> items, Dictionary<Guid, decimal> requirements,
        HashSet<Guid> path, int depth, CancellationToken ct)
    {
        if (depth > 20 || !path.Add(bom.ProductItemId)) return false;
        var lines = await db.EngineeringBomLines.AsNoTracking().Where(x => x.BomId == bom.Id)
            .OrderBy(x => x.Sequence).ToListAsync(ct);
        foreach (var line in lines)
        {
            if (!items.TryGetValue(line.ComponentItemId, out var component)) return false;
            decimal gross;
            try
            {
                gross = requiredOutput / bom.OutputQuantity * line.QuantityPerOutput *
                    (1m + line.ScrapAllowancePercent / 100m);
                if (gross <= 0m || gross > 999999999999m) return false;
                requirements[component.Id] = requirements.GetValueOrDefault(component.Id) + gross;
                if (requirements[component.Id] > 999999999999m) return false;
            }
            catch (OverflowException) { return false; }

            if (component.ItemType is UmiMomEngineeringItemType.SemiFinished or UmiMomEngineeringItemType.FinishedProduct)
            {
                var childBom = await db.EngineeringBoms.AsNoTracking().Where(x => x.ProjectId == projectId &&
                        x.ProductItemId == component.Id && x.Status == UmiMomEngineeringBomStatus.Approved &&
                        x.EffectiveFrom <= effectiveAt)
                    .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync(ct);
                if (childBom is not null && !await ExplodeAsync(db, projectId, childBom, gross,
                    effectiveAt, items, requirements, path, depth + 1, ct))
                    return false;
            }
        }
        path.Remove(bom.ProductItemId);
        return true;
    }
}
