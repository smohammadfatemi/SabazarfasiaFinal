using Microsoft.EntityFrameworkCore;

public sealed record UmiMomWorkCenterCreateRequest(string? Code, string? Name, int? AvailableMinutesPerShift,
    int? ShiftsPerDay, decimal? EfficiencyPercent);

public sealed record UmiMomWorkCenterUpdateRequest(string? Name, int? AvailableMinutesPerShift,
    int? ShiftsPerDay, decimal? EfficiencyPercent, bool? IsActive);

public sealed record UmiMomRoutingCreateRequest(Guid ProductItemId, Guid WorkCenterId, int? Sequence,
    string? OperationCode, string? OperationName, decimal? SetupMinutes, decimal? RunMinutesPerUnit,
    string? EffectiveFromJalali, string? EffectiveToJalali);

public sealed record UmiMomRoutingUpdateRequest(Guid WorkCenterId, string? OperationCode,
    string? OperationName, decimal? SetupMinutes, decimal? RunMinutesPerUnit,
    string? EffectiveFromJalali, string? EffectiveToJalali, bool? IsActive);

public sealed record UmiMomCapacityCheckRequest(Guid ProductItemId, decimal? OutputQuantity,
    string? EffectiveOnJalali, int? PlanningDays);

public static class UmiMomProductionEndpoints
{
    public static IEndpointRouteBuilder MapProductionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/production/work-centers",
            async (Guid projectId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var rows = await db.WorkCenters.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .OrderBy(x => x.Code).Select(x => new {
                        x.Id, x.ProjectId, x.Code, x.Name, x.AvailableMinutesPerShift,
                        x.ShiftsPerDay, x.EfficiencyPercent, x.IsActive
                    }).ToListAsync(ct);
                return Results.Ok(rows);
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/production/work-centers",
            async (Guid projectId, UmiMomWorkCenterCreateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var code = (request.Code ?? "").Trim().ToUpperInvariant();
                var name = (request.Name ?? "").Trim();
                var minutes = request.AvailableMinutesPerShift ?? 0;
                var shifts = request.ShiftsPerDay ?? 0;
                var efficiency = request.EfficiencyPercent ?? 0m;
                if (code.Length is < 1 or > 80 || name.Length is < 1 or > 180 ||
                    minutes is < 1 or > 1440 || shifts is < 1 or > 4 || efficiency is <= 0m or > 100m)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["workCenter"] = ["کد، نام، زمان شیفت، تعداد شیفت و راندمان مرکز کاری معتبر نیست."] });
                if (await db.WorkCenters.AnyAsync(x => x.ProjectId == projectId && x.Code == code, ct))
                    return Results.Conflict(new { error = "work_center_code_exists" });
                var center = new UmiMomWorkCenter { ProjectId = projectId, Code = code, Name = name,
                    AvailableMinutesPerShift = minutes, ShiftsPerDay = shifts, EfficiencyPercent = efficiency };
                db.WorkCenters.Add(center);
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/production/work-centers/{center.Id}",
                    new { center.Id, center.ProjectId, center.Code, center.Name, center.AvailableMinutesPerShift,
                        center.ShiftsPerDay, center.EfficiencyPercent, center.IsActive });
            });

        endpoints.MapPut("/api/umi-mom/projects/{projectId:guid}/production/work-centers/{workCenterId:guid}",
            async (Guid projectId, Guid workCenterId, UmiMomWorkCenterUpdateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var center = await db.WorkCenters.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == workCenterId, ct);
                if (center is null) return Results.NotFound();
                var name = (request.Name ?? "").Trim();
                var minutes = request.AvailableMinutesPerShift ?? 0;
                var shifts = request.ShiftsPerDay ?? 0;
                var efficiency = request.EfficiencyPercent ?? 0m;
                if (name.Length is < 1 or > 180 || minutes is < 1 or > 1440 ||
                    shifts is < 1 or > 4 || efficiency is <= 0m or > 100m)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["workCenter"] = ["مشخصات ظرفیت مرکز کاری معتبر نیست."] });
                center.Name = name;
                center.AvailableMinutesPerShift = minutes;
                center.ShiftsPerDay = shifts;
                center.EfficiencyPercent = efficiency;
                if (request.IsActive.HasValue) center.IsActive = request.IsActive.Value;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { center.Id, center.Code, center.Name, center.AvailableMinutesPerShift,
                    center.ShiftsPerDay, center.EfficiencyPercent, center.IsActive });
            });

        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/production/routings",
            async (Guid projectId, Guid? productItemId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var query = db.RoutingOperations.AsNoTracking().Where(x => x.ProjectId == projectId);
                if (productItemId.HasValue) query = query.Where(x => x.ProductItemId == productItemId.Value);
                var routes = await query.OrderBy(x => x.ProductItemId).ThenBy(x => x.Sequence)
                    .ThenByDescending(x => x.EffectiveFrom).ToListAsync(ct);
                var itemIds = routes.Select(x => x.ProductItemId).Distinct().ToArray();
                var centerIds = routes.Select(x => x.WorkCenterId).Distinct().ToArray();
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId && itemIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                var centers = await db.WorkCenters.AsNoTracking().Where(x => x.ProjectId == projectId && centerIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                return Results.Ok(routes.Select(x => new {
                    x.Id, x.ProjectId, x.ProductItemId,
                    productCode = items.GetValueOrDefault(x.ProductItemId)?.Code ?? "",
                    productName = items.GetValueOrDefault(x.ProductItemId)?.Name ?? "",
                    x.WorkCenterId, workCenterCode = centers.GetValueOrDefault(x.WorkCenterId)?.Code ?? "",
                    workCenterName = centers.GetValueOrDefault(x.WorkCenterId)?.Name ?? "",
                    x.Sequence, x.OperationCode, x.OperationName, x.SetupMinutes, x.RunMinutesPerUnit,
                    effectiveFromJalali = UmiMomJalaliDate.Format(x.EffectiveFrom),
                    effectiveToJalali = x.EffectiveTo.HasValue ? UmiMomJalaliDate.Format(x.EffectiveTo.Value) : null,
                    x.IsActive
                }).ToArray());
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/production/routings",
            async (Guid projectId, UmiMomRoutingCreateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var item = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ProductItemId && x.IsActive &&
                    (x.ItemType == UmiMomEngineeringItemType.SemiFinished || x.ItemType == UmiMomEngineeringItemType.FinishedProduct), ct);
                var center = await db.WorkCenters.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.WorkCenterId && x.IsActive, ct);
                var code = (request.OperationCode ?? "").Trim().ToUpperInvariant();
                var name = (request.OperationName ?? "").Trim();
                if (item is null || center is null)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["routing"] = ["محصول یا مرکز کاری فعال در همین پروژه انتخاب نشده است."] });
                if (request.Sequence is null or < 1 or > 999 || code.Length is < 1 or > 80 ||
                    name.Length is < 1 or > 180 || request.SetupMinutes is null or < 0m or > 999999999999m ||
                    request.RunMinutesPerUnit is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveFromJalali, out var effectiveFrom))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["routing"] = ["توالی، نام عملیات، زمان آماده‌سازی، زمان اجرا یا تاریخ اثرگذاری معتبر نیست."] });
                DateOnly? effectiveTo = null;
                if (!string.IsNullOrWhiteSpace(request.EffectiveToJalali))
                {
                    if (!UmiMomJalaliDate.TryParse(request.EffectiveToJalali, out var parsedTo) || parsedTo < effectiveFrom)
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["effectiveToJalali"] = ["تاریخ پایان اعتبار باید شمسی و برابر یا بعد از تاریخ شروع باشد."] });
                    effectiveTo = parsedTo;
                }
                if (await db.RoutingOperations.AnyAsync(x => x.ProjectId == projectId &&
                    x.ProductItemId == item.Id && x.Sequence == request.Sequence.Value &&
                    x.EffectiveFrom == effectiveFrom, ct))
                    return Results.Conflict(new { error = "routing_sequence_version_exists" });
                var operation = new UmiMomRoutingOperation { ProjectId = projectId, ProductItemId = item.Id,
                    WorkCenterId = center.Id, Sequence = request.Sequence.Value, OperationCode = code,
                    OperationName = name, SetupMinutes = request.SetupMinutes.Value,
                    RunMinutesPerUnit = request.RunMinutesPerUnit.Value, EffectiveFrom = effectiveFrom, EffectiveTo = effectiveTo };
                db.RoutingOperations.Add(operation);
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/production/routings/{operation.Id}",
                    new { operation.Id, operation.ProductItemId, operation.WorkCenterId, operation.Sequence,
                        operation.OperationCode, operation.OperationName, operation.SetupMinutes, operation.RunMinutesPerUnit,
                        effectiveFromJalali = UmiMomJalaliDate.Format(operation.EffectiveFrom),
                        effectiveToJalali = operation.EffectiveTo.HasValue ? UmiMomJalaliDate.Format(operation.EffectiveTo.Value) : null });
            });

        endpoints.MapPut("/api/umi-mom/projects/{projectId:guid}/production/routings/{routingId:guid}",
            async (Guid projectId, Guid routingId, UmiMomRoutingUpdateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var operation = await db.RoutingOperations.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == routingId, ct);
                if (operation is null) return Results.NotFound();
                var center = await db.WorkCenters.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.WorkCenterId && x.IsActive, ct);
                var code = (request.OperationCode ?? "").Trim().ToUpperInvariant();
                var name = (request.OperationName ?? "").Trim();
                if (center is null || code.Length is < 1 or > 80 || name.Length is < 1 or > 180 ||
                    request.SetupMinutes is null or < 0m or > 999999999999m ||
                    request.RunMinutesPerUnit is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveFromJalali, out var effectiveFrom))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["routing"] = ["مشخصات عملیات یا مرکز کاری معتبر نیست."] });
                DateOnly? effectiveTo = null;
                if (!string.IsNullOrWhiteSpace(request.EffectiveToJalali))
                {
                    if (!UmiMomJalaliDate.TryParse(request.EffectiveToJalali, out var parsedTo) || parsedTo < effectiveFrom)
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["effectiveToJalali"] = ["تاریخ پایان اعتبار معتبر نیست."] });
                    effectiveTo = parsedTo;
                }
                if (await db.RoutingOperations.AnyAsync(x => x.ProjectId == projectId && x.ProductItemId == operation.ProductItemId &&
                    x.Sequence == operation.Sequence && x.EffectiveFrom == effectiveFrom && x.Id != routingId, ct))
                    return Results.Conflict(new { error = "routing_sequence_version_exists" });
                operation.WorkCenterId = center.Id;
                operation.OperationCode = code;
                operation.OperationName = name;
                operation.SetupMinutes = request.SetupMinutes.Value;
                operation.RunMinutesPerUnit = request.RunMinutesPerUnit.Value;
                operation.EffectiveFrom = effectiveFrom;
                operation.EffectiveTo = effectiveTo;
                if (request.IsActive.HasValue) operation.IsActive = request.IsActive.Value;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { operation.Id, operation.Sequence, operation.OperationCode, operation.OperationName,
                    effectiveFromJalali = UmiMomJalaliDate.Format(operation.EffectiveFrom),
                    effectiveToJalali = operation.EffectiveTo.HasValue ? UmiMomJalaliDate.Format(operation.EffectiveTo.Value) : null,
                    operation.IsActive });
            });

        endpoints.MapDelete("/api/umi-mom/projects/{projectId:guid}/production/routings/{routingId:guid}",
            async (Guid projectId, Guid routingId, UmiMomDbContext db, CancellationToken ct) =>
            {
                var operation = await db.RoutingOperations.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == routingId, ct);
                if (operation is null) return Results.NotFound();
                operation.IsActive = false;
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/production/capacity-check",
            async (Guid projectId, UmiMomCapacityCheckRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                if (request.OutputQuantity is null or <= 0m or > 999999999999m ||
                    request.PlanningDays is null or < 1 or > 365 ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveOnJalali, out var effectiveAt))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["capacity"] = ["مقدار تولید، افق روزانه و تاریخ شمسی معتبر نیست."] });
                var product = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ProductItemId && x.IsActive, ct);
                if (product is null) return Results.NotFound();
                if (product.ItemType is not (UmiMomEngineeringItemType.SemiFinished or UmiMomEngineeringItemType.FinishedProduct))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["productItemId"] = ["قلم برنامه‌ریزی ظرفیت باید نیمه‌ساخته یا محصول نهایی باشد."] });
                var eligibleRoutes = await db.RoutingOperations.AsNoTracking().Where(x => x.ProjectId == projectId &&
                    x.ProductItemId == product.Id && x.IsActive && x.EffectiveFrom <= effectiveAt &&
                    (x.EffectiveTo == null || x.EffectiveTo >= effectiveAt))
                    .ToListAsync(ct);
                var routes = eligibleRoutes.GroupBy(x => x.Sequence)
                    .Select(group => group.OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id).First())
                    .OrderBy(x => x.Sequence).ToList();
                if (routes.Count == 0) return Results.Conflict(new { error = "no_effective_routing_for_product" });
                var centerIds = routes.Select(x => x.WorkCenterId).Distinct().ToArray();
                var centers = await db.WorkCenters.AsNoTracking().Where(x => x.ProjectId == projectId &&
                    x.IsActive && centerIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
                if (centers.Count != centerIds.Length) return Results.Conflict(new { error = "routing_has_inactive_work_center" });
                var operations = routes.Select(route =>
                {
                    var center = centers[route.WorkCenterId];
                    var required = route.SetupMinutes + route.RunMinutesPerUnit * request.OutputQuantity.Value;
                    return new { route.Sequence, route.OperationCode, route.OperationName,
                        workCenterId = center.Id, workCenterCode = center.Code, workCenterName = center.Name,
                        requiredMinutes = required };
                }).ToArray();
                var workCenterLoads = operations.GroupBy(x => x.workCenterId).Select(group =>
                {
                    var center = centers[group.Key];
                    var required = group.Sum(x => x.requiredMinutes);
                    var dailyAvailable = center.AvailableMinutesPerShift * center.ShiftsPerDay * center.EfficiencyPercent / 100m;
                    var horizonAvailable = dailyAvailable * request.PlanningDays.Value;
                    var requiredDaysValue = decimal.Ceiling(required / dailyAvailable);
                    var requiredDays = requiredDaysValue > int.MaxValue ? int.MaxValue : (int)requiredDaysValue;
                    return new {
                        workCenterId = center.Id, workCenterCode = center.Code, workCenterName = center.Name,
                        operationSequences = group.Select(x => x.Sequence).OrderBy(x => x).ToArray(),
                        requiredMinutes = decimal.Round(required, 3, MidpointRounding.AwayFromZero),
                        dailyAvailableMinutes = decimal.Round(dailyAvailable, 3, MidpointRounding.AwayFromZero),
                        availableInHorizonMinutes = decimal.Round(horizonAvailable, 3, MidpointRounding.AwayFromZero),
                        requiredDays,
                        shortfallMinutes = decimal.Round(Math.Max(0m, required - horizonAvailable), 3, MidpointRounding.AwayFromZero)
                    };
                }).OrderByDescending(x => x.requiredDays).ThenByDescending(x => x.shortfallMinutes).ToArray();
                return Results.Ok(new {
                    productItemId = product.Id, product.Code, product.Name,
                    request.OutputQuantity, request.PlanningDays,
                    effectiveOnJalali = UmiMomJalaliDate.Format(effectiveAt),
                    isFeasible = workCenterLoads.All(x => x.shortfallMinutes == 0m),
                    bottleneckWorkCenter = workCenterLoads.First(),
                    workCenters = workCenterLoads,
                    operations
                });
            });
            });

        return endpoints;
    }
}
