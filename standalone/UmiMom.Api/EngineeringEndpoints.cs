using System.Globalization;
using Microsoft.EntityFrameworkCore;

public sealed record UmiMomEngineeringItemCreateRequest(
    string? Code, string? Name, string? ItemType, string? UnitCode, string? Specification);

public sealed record UmiMomEngineeringItemUpdateRequest(
    string? Name, string? UnitCode, string? Specification, bool? IsActive);

public sealed record UmiMomEngineeringBomCreateRequest(
    Guid ProductItemId, string? Version, decimal? OutputQuantity, string? EffectiveFromJalali);

public sealed record UmiMomEngineeringBomUpdateRequest(string? Version, decimal? OutputQuantity, string? EffectiveFromJalali);

public sealed record UmiMomEngineeringBomLineCreateRequest(
    Guid ComponentItemId, decimal? QuantityPerOutput, decimal? ScrapAllowancePercent);

public sealed record UmiMomEngineeringBomExplosionRequest(decimal? OutputQuantity, string? EffectiveOnJalali);

public static class UmiMomJalaliDate
{
    public static bool TryParse(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim()
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9')
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2').Replace('٣', '3')
            .Replace('٤', '4').Replace('٥', '5').Replace('٦', '6').Replace('٧', '7')
            .Replace('٨', '8').Replace('٩', '9');
        var parts = normalized.Split(new[] { '/', '-' }, StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            return false;
        try
        {
            var calendar = new PersianCalendar();
            date = DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static string Format(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = calendar.GetYear(date.ToDateTime(TimeOnly.MinValue)).ToString("0000", CultureInfo.InvariantCulture) + "/" +
            calendar.GetMonth(date.ToDateTime(TimeOnly.MinValue)).ToString("00", CultureInfo.InvariantCulture) + "/" +
            calendar.GetDayOfMonth(date.ToDateTime(TimeOnly.MinValue)).ToString("00", CultureInfo.InvariantCulture);
        return value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳')
            .Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷')
            .Replace('8', '۸').Replace('9', '۹');
    }
}

public static class UmiMomEngineeringEndpoints
{
    public static IEndpointRouteBuilder MapEngineeringEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/engineering/items",
            async (Guid projectId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .OrderBy(x => x.Code)
                    .Select(x => new { x.Id, x.ProjectId, x.Code, x.Name, itemType = x.ItemType.ToString(),
                        x.UnitCode, x.Specification, x.IsActive, x.CreatedAtUtc })
                    .ToListAsync(ct);
                return Results.Ok(items);
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/engineering/items",
            async (Guid projectId, UmiMomEngineeringItemCreateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var code = (request.Code ?? "").Trim().ToUpperInvariant();
                var name = (request.Name ?? "").Trim();
                var unit = (request.UnitCode ?? "").Trim().ToUpperInvariant();
                var specification = (request.Specification ?? "").Trim();
                if (code.Length is < 1 or > 80 || name.Length is < 1 or > 180 ||
                    unit.Length is < 1 or > 24 || specification.Length > 1000 ||
                    !Enum.TryParse<UmiMomEngineeringItemType>(request.ItemType, true, out var itemType) ||
                    !Enum.IsDefined(itemType))
                    return Results.ValidationProblem(new Dictionary<string, string[]> {
                        ["item"] = ["کد، نام، نوع قلم و واحد معتبر نیست."]
                    });
                if (await db.EngineeringItems.AnyAsync(x => x.ProjectId == projectId && x.Code == code, ct))
                    return Results.Conflict(new { error = "engineering_item_code_exists" });
                var item = new UmiMomEngineeringItem {
                    ProjectId = projectId, Code = code, Name = name, ItemType = itemType,
                    UnitCode = unit, Specification = specification
                };
                db.EngineeringItems.Add(item);
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/engineering/items/{item.Id}",
                    new { item.Id, item.ProjectId, item.Code, item.Name, itemType = item.ItemType.ToString(), item.UnitCode, item.Specification, item.IsActive });
            });

        endpoints.MapPut("/api/umi-mom/projects/{projectId:guid}/engineering/items/{itemId:guid}",
            async (Guid projectId, Guid itemId, UmiMomEngineeringItemUpdateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var item = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == itemId, ct);
                if (item is null) return Results.NotFound();
                var name = (request.Name ?? "").Trim();
                var unit = (request.UnitCode ?? "").Trim().ToUpperInvariant();
                var specification = (request.Specification ?? "").Trim();
                if (name.Length is < 1 or > 180 || unit.Length is < 1 or > 24 || specification.Length > 1000)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["item"] = ["نام، واحد یا مشخصات قلم معتبر نیست."] });
                item.Name = name;
                item.UnitCode = unit;
                item.Specification = specification;
                if (request.IsActive.HasValue) item.IsActive = request.IsActive.Value;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { item.Id, item.ProjectId, item.Code, item.Name, itemType = item.ItemType.ToString(), item.UnitCode, item.Specification, item.IsActive });
            });

        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/engineering/boms",
            async (Guid projectId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var boms = await db.EngineeringBoms.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .OrderBy(x => x.ProductItemId).ThenByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Version)
                    .ToListAsync(ct);
                var bomIds = boms.Select(x => x.Id).ToArray();
                var lines = await db.EngineeringBomLines.AsNoTracking().Where(x => bomIds.Contains(x.BomId))
                    .OrderBy(x => x.Sequence).ToListAsync(ct);
                var itemIds = lines.Select(x => x.ComponentItemId).Concat(boms.Select(x => x.ProductItemId)).Distinct().ToArray();
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId && itemIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                return Results.Ok(boms.Select(bom => new {
                    bom.Id, bom.ProjectId, bom.ProductItemId,
                    productCode = items.GetValueOrDefault(bom.ProductItemId)?.Code ?? "",
                    productName = items.GetValueOrDefault(bom.ProductItemId)?.Name ?? "",
                    bom.Version, bom.OutputQuantity, effectiveFromJalali = UmiMomJalaliDate.Format(bom.EffectiveFrom),
                    status = bom.Status.ToString().ToUpperInvariant(), bom.CreatedAtUtc, bom.ApprovedAtUtc,
                    lines = lines.Where(line => line.BomId == bom.Id).Select(line => new {
                        line.Id, line.ComponentItemId,
                        componentCode = items.GetValueOrDefault(line.ComponentItemId)?.Code ?? "",
                        componentName = items.GetValueOrDefault(line.ComponentItemId)?.Name ?? "",
                        line.QuantityPerOutput, line.ScrapAllowancePercent, line.Sequence
                    }).ToArray()
                }).ToArray());
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/engineering/boms",
            async (Guid projectId, UmiMomEngineeringBomCreateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var version = (request.Version ?? "").Trim().ToUpperInvariant();
                if (version.Length is < 1 or > 40 || request.OutputQuantity is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveFromJalali, out var effectiveFrom))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["bom"] = ["نسخه، مقدار خروجی یا تاریخ اثرگذاری فرمول معتبر نیست."] });
                var product = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ProductItemId && x.IsActive, ct);
                if (product is null || product.ItemType is not (UmiMomEngineeringItemType.SemiFinished or UmiMomEngineeringItemType.FinishedProduct))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["product"] = ["محصول مادر باید قلم نیمه‌ساخته یا محصول نهایی فعال در همین پروژه باشد."] });
                if (await db.EngineeringBoms.AnyAsync(x => x.ProjectId == projectId && x.ProductItemId == product.Id && x.Version == version, ct))
                    return Results.Conflict(new { error = "engineering_bom_version_exists" });
                var bom = new UmiMomEngineeringBom { ProjectId = projectId, ProductItemId = product.Id,
                    Version = version, OutputQuantity = request.OutputQuantity.Value, EffectiveFrom = effectiveFrom };
                db.EngineeringBoms.Add(bom);
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/engineering/boms/{bom.Id}",
                    new { bom.Id, bom.ProjectId, bom.ProductItemId, bom.Version, bom.OutputQuantity,
                        effectiveFromJalali = UmiMomJalaliDate.Format(bom.EffectiveFrom), status = "DRAFT" });
            });

        endpoints.MapPut("/api/umi-mom/projects/{projectId:guid}/engineering/boms/{bomId:guid}",
            async (Guid projectId, Guid bomId, UmiMomEngineeringBomUpdateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var bom = await db.EngineeringBoms.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == bomId, ct);
                if (bom is null) return Results.NotFound();
                if (bom.Status != UmiMomEngineeringBomStatus.Draft)
                    return Results.Conflict(new { error = "approved_bom_is_immutable" });
                var version = (request.Version ?? "").Trim().ToUpperInvariant();
                if (version.Length is < 1 or > 40 || request.OutputQuantity is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveFromJalali, out var effectiveFrom))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["bom"] = ["نسخه، مقدار خروجی یا تاریخ اثرگذاری فرمول معتبر نیست."] });
                if (await db.EngineeringBoms.AnyAsync(x => x.ProjectId == projectId && x.ProductItemId == bom.ProductItemId &&
                    x.Version == version && x.Id != bomId, ct))
                    return Results.Conflict(new { error = "engineering_bom_version_exists" });
                bom.Version = version;
                bom.OutputQuantity = request.OutputQuantity.Value;
                bom.EffectiveFrom = effectiveFrom;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { bom.Id, bom.Version, bom.OutputQuantity,
                    effectiveFromJalali = UmiMomJalaliDate.Format(bom.EffectiveFrom), status = "DRAFT" });
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/engineering/boms/{bomId:guid}/lines",
            async (Guid projectId, Guid bomId, UmiMomEngineeringBomLineCreateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var bom = await db.EngineeringBoms.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == bomId, ct);
                var component = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ComponentItemId && x.IsActive, ct);
                if (bom is null || component is null) return Results.NotFound();
                if (bom.Status != UmiMomEngineeringBomStatus.Draft)
                    return Results.Conflict(new { error = "approved_bom_is_immutable" });
                if (component.Id == bom.ProductItemId || request.QuantityPerOutput is null or <= 0m or > 999999999999m ||
                    request.ScrapAllowancePercent is null or < 0m or > 100m ||
                    await db.EngineeringBomLines.AnyAsync(x => x.BomId == bomId && x.ComponentItemId == component.Id, ct))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["line"] = ["قلم جزء، مقدار مصرف، ضایعات یا تکرار ردیف معتبر نیست."] });
                var sequence = (await db.EngineeringBomLines.Where(x => x.BomId == bomId)
                    .Select(x => (int?)x.Sequence).MaxAsync(ct) ?? 0) + 1;
                var line = new UmiMomEngineeringBomLine { BomId = bomId, ComponentItemId = component.Id,
                    QuantityPerOutput = request.QuantityPerOutput.Value,
                    ScrapAllowancePercent = request.ScrapAllowancePercent.Value, Sequence = sequence };
                db.EngineeringBomLines.Add(line);
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines/{line.Id}",
                    new { line.Id, line.BomId, line.ComponentItemId, component.Code, component.Name,
                        line.QuantityPerOutput, line.ScrapAllowancePercent, line.Sequence });
            });

        endpoints.MapDelete("/api/umi-mom/projects/{projectId:guid}/engineering/boms/{bomId:guid}/lines/{lineId:guid}",
            async (Guid projectId, Guid bomId, Guid lineId, UmiMomDbContext db, CancellationToken ct) =>
            {
                var bom = await db.EngineeringBoms.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == bomId, ct);
                if (bom is null) return Results.NotFound();
                if (bom.Status != UmiMomEngineeringBomStatus.Draft)
                    return Results.Conflict(new { error = "approved_bom_is_immutable" });
                var line = await db.EngineeringBomLines.SingleOrDefaultAsync(x => x.BomId == bomId && x.Id == lineId, ct);
                if (line is null) return Results.NotFound();
                db.EngineeringBomLines.Remove(line);
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/engineering/boms/{bomId:guid}/explode",
            async (Guid projectId, Guid bomId, UmiMomEngineeringBomExplosionRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var bom = await db.EngineeringBoms.AsNoTracking().SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == bomId, ct);
                if (bom is null) return Results.NotFound();
                if (bom.Status != UmiMomEngineeringBomStatus.Approved)
                    return Results.Conflict(new { error = "bom_must_be_approved_before_explosion" });
                if (request.OutputQuantity is null or <= 0m or > 999999999999m)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["outputQuantity"] = ["مقدار محصول برای محاسبه نیاز مواد باید مثبت و معتبر باشد."] });
                var effectiveAt = bom.EffectiveFrom;
                if (!string.IsNullOrWhiteSpace(request.EffectiveOnJalali))
                {
                    if (!UmiMomJalaliDate.TryParse(request.EffectiveOnJalali, out effectiveAt))
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["effectiveOnJalali"] = ["تاریخ شمسی معتبر نیست."] });
                    if (effectiveAt < bom.EffectiveFrom)
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["effectiveOnJalali"] = ["تاریخ محاسبه نمی‌تواند پیش از تاریخ اثرگذاری نسخه باشد."] });
                }
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .ToDictionaryAsync(x => x.Id, ct);
                var requirements = new Dictionary<Guid, decimal>();
                var success = await ExplodeBomAsync(db, projectId, bom, request.OutputQuantity.Value,
                    effectiveAt, items, requirements, new HashSet<Guid>(), 0, ct);
                if (!success) return Results.Conflict(new { error = "engineering_bom_cycle_or_depth_limit" });
                var result = requirements.OrderBy(x => items[x.Key].Code).Select(x => new {
                    itemId = x.Key, code = items[x.Key].Code, name = items[x.Key].Name,
                    unitCode = items[x.Key].UnitCode,
                    requiredQuantity = decimal.Round(x.Value, 6, MidpointRounding.AwayFromZero)
                }).ToArray();
                return Results.Ok(new {
                    bomId = bom.Id, bomVersion = bom.Version, productItemId = bom.ProductItemId,
                    productCode = items.GetValueOrDefault(bom.ProductItemId)?.Code ?? "",
                    outputQuantity = request.OutputQuantity.Value,
                    effectiveOnJalali = UmiMomJalaliDate.Format(effectiveAt),
                    requirements = result
                });
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/engineering/boms/{bomId:guid}/approve",
            async (Guid projectId, Guid bomId, HttpContext context, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!context.User.IsInRole("Admin") && !context.User.IsInRole("Planner")) return Results.Forbid();
                await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
                var bom = await db.EngineeringBoms.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == bomId, ct);
                if (bom is null) return Results.NotFound();
                if (bom.Status != UmiMomEngineeringBomStatus.Draft)
                    return Results.Conflict(new { error = "bom_is_not_draft" });
                var lines = await db.EngineeringBomLines.Where(x => x.BomId == bomId).ToListAsync(ct);
                if (lines.Count == 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["bom"] = ["فرمول بدون جزء قابل تأیید نیست."] });
                var components = await db.EngineeringItems.Where(x => x.ProjectId == projectId &&
                    lines.Select(line => line.ComponentItemId).Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync(ct);
                if (components.Count != lines.Count) return Results.Conflict(new { error = "bom_contains_inactive_or_missing_components" });
                if (await HasCycleAsync(db, projectId, bom.ProductItemId, bom.Id, bom.EffectiveFrom, new HashSet<Guid>(), ct))
                    return Results.Conflict(new { error = "engineering_bom_cycle_detected" });
                bom.Status = UmiMomEngineeringBomStatus.Approved;
                bom.ApprovedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return Results.Ok(new { bom.Id, status = "APPROVED", bom.ApprovedAtUtc });
            });

        return endpoints;
    }

    private static async Task<bool> ExplodeBomAsync(UmiMomDbContext db, Guid projectId,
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
                if (childBom is not null && !await ExplodeBomAsync(db, projectId, childBom, gross,
                    effectiveAt, items, requirements, path, depth + 1, ct))
                    return false;
            }
        }
        path.Remove(bom.ProductItemId);
        return true;
    }

    private static async Task<bool> HasCycleAsync(UmiMomDbContext db, Guid projectId, Guid productItemId,
        Guid currentBomId, DateOnly effectiveAt, HashSet<Guid> path, CancellationToken ct)
    {
        if (!path.Add(productItemId)) return true;
        var componentIds = await db.EngineeringBomLines.Where(x => x.BomId == currentBomId)
            .Select(x => x.ComponentItemId).ToListAsync(ct);
        foreach (var componentId in componentIds)
        {
            if (path.Contains(componentId)) return true;
            var childBom = await db.EngineeringBoms.Where(x => x.ProjectId == projectId &&
                    x.ProductItemId == componentId && x.Status == UmiMomEngineeringBomStatus.Approved &&
                    x.EffectiveFrom <= effectiveAt)
                .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id)
                .Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
            if (childBom.HasValue && await HasCycleAsync(db, projectId, componentId, childBom.Value, effectiveAt, path, ct))
                return true;
        }
        path.Remove(productItemId);
        return false;
    }
}
