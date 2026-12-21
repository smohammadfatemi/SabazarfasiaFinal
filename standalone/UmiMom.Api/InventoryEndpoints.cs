using Microsoft.EntityFrameworkCore;

public sealed record UmiMomInventoryReceiptRequest(Guid ItemId, string? LotCode, string? WarehouseCode,
    decimal? Quantity, decimal? UnitCost, string? ReceivedOnJalali, string? ExpiresOnJalali);

public sealed record UmiMomInventoryQualityUpdateRequest(string? QualityStatus, string? ReferenceCode, string? Notes);

public sealed record UmiMomMrpNetRequirementsRequest(Guid ProductItemId, decimal? OutputQuantity, string? EffectiveOnJalali);
public sealed record UmiMomMaterialReservationRequest(Guid ProductItemId, decimal? OutputQuantity,
    string? EffectiveOnJalali, string? ReferenceCode);

public sealed record UmiMomMaterialReservationReleaseRequest(string? ReferenceCode, string? Notes);

public static class UmiMomInventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/inventory/lots",
            async (Guid projectId, Guid? itemId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var query = db.InventoryLots.AsNoTracking().Where(x => x.ProjectId == projectId);
                if (itemId.HasValue) query = query.Where(x => x.ItemId == itemId.Value);
                var lots = await query.OrderBy(x => x.ItemId).ThenBy(x => x.ReceivedOn).ThenBy(x => x.LotCode).ToListAsync(ct);
                var ids = lots.Select(x => x.ItemId).Distinct().ToArray();
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId && ids.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                return Results.Ok(lots.Select(x => new {
                    x.Id, x.ProjectId, x.ItemId, itemCode = items.GetValueOrDefault(x.ItemId)?.Code ?? "",
                    itemName = items.GetValueOrDefault(x.ItemId)?.Name ?? "",
                    x.LotCode, x.WarehouseCode, x.OnHandQuantity, x.ReservedQuantity,
                    availableQuantity = x.OnHandQuantity - x.ReservedQuantity, x.UnitCost,
                    receivedOnJalali = UmiMomJalaliDate.Format(x.ReceivedOn),
                    expiresOnJalali = x.ExpiresOn.HasValue ? UmiMomJalaliDate.Format(x.ExpiresOn.Value) : null,
                    qualityStatus = x.QualityStatus.ToString().ToUpperInvariant()
                }).ToArray());
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/inventory/receipts",
            async (Guid projectId, UmiMomInventoryReceiptRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var item = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ItemId && x.IsActive, ct);
                var lotCode = (request.LotCode ?? "").Trim().ToUpperInvariant();
                var warehouse = (request.WarehouseCode ?? "").Trim().ToUpperInvariant();
                if (item is null || lotCode.Length is < 1 or > 100 || warehouse.Length is < 1 or > 80 ||
                    request.Quantity is null or <= 0m or > 999999999999m ||
                    request.UnitCost is null or < 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.ReceivedOnJalali, out var receivedOn))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["receipt"] = ["قلم، شماره بچ، انبار، مقدار، بهای واحد یا تاریخ ورود معتبر نیست."] });
                DateOnly? expiresOn = null;
                if (!string.IsNullOrWhiteSpace(request.ExpiresOnJalali))
                {
                    if (!UmiMomJalaliDate.TryParse(request.ExpiresOnJalali, out var parsedExpiry) || parsedExpiry < receivedOn)
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["expiresOnJalali"] = ["تاریخ انقضا باید شمسی و برابر یا بعد از تاریخ ورود باشد."] });
                    expiresOn = parsedExpiry;
                }
                if (await db.InventoryLots.AnyAsync(x => x.ProjectId == projectId && x.LotCode == lotCode, ct))
                    return Results.Conflict(new { error = "inventory_lot_code_exists" });
                var lot = new UmiMomInventoryLot { ProjectId = projectId, ItemId = item.Id,
                    LotCode = lotCode, WarehouseCode = warehouse, OnHandQuantity = request.Quantity.Value,
                    UnitCost = request.UnitCost.Value, ReceivedOn = receivedOn, ExpiresOn = expiresOn,
                    QualityStatus = UmiMomInventoryQualityStatus.Quarantine };
                db.InventoryLots.Add(lot);
                db.InventoryMovements.Add(new UmiMomInventoryMovement { ProjectId = projectId, LotId = lot.Id,
                    MovementType = UmiMomInventoryMovementType.Receipt, Quantity = request.Quantity.Value,
                    ReferenceCode = lotCode, Notes = "ورود اولیه؛ تا تأیید کیفیت در قرنطینه است." });
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/inventory/lots/{lot.Id}",
                    new { lot.Id, lot.ItemId, item.Code, item.Name, lot.LotCode, lot.WarehouseCode,
                        lot.OnHandQuantity, lot.ReservedQuantity, lot.UnitCost,
                        receivedOnJalali = UmiMomJalaliDate.Format(lot.ReceivedOn),
                        expiresOnJalali = lot.ExpiresOn.HasValue ? UmiMomJalaliDate.Format(lot.ExpiresOn.Value) : null,
                        qualityStatus = "QUARANTINE" });
            });

        endpoints.MapPut("/api/umi-mom/projects/{projectId:guid}/inventory/lots/{lotId:guid}/quality",
            async (Guid projectId, Guid lotId, UmiMomInventoryQualityUpdateRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                var lot = await db.InventoryLots.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.Id == lotId, ct);
                if (lot is null) return Results.NotFound();
                if (!Enum.TryParse<UmiMomInventoryQualityStatus>(request.QualityStatus, true, out var status) ||
                    !Enum.IsDefined(status))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["qualityStatus"] = ["وضعیت کیفیت معتبر نیست."] });
                var reference = (request.ReferenceCode ?? "").Trim();
                var notes = (request.Notes ?? "").Trim();
                if (reference.Length is < 1 or > 100 || notes.Length > 1000)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["qualityEvidence"] = ["شماره مدرک کنترل کیفیت الزامی و توضیحات باید حداکثر ۱۰۰۰ نویسه باشد."] });
                if (lot.QualityStatus == status) return Results.Conflict(new { error = "inventory_quality_status_unchanged" });
                var previous = lot.QualityStatus;
                lot.QualityStatus = status;
                var previousLabel = previous switch {
                    UmiMomInventoryQualityStatus.Quarantine => "قرنطینه",
                    UmiMomInventoryQualityStatus.Released => "آزادشده",
                    _ => "مردود"
                };
                var currentLabel = status switch {
                    UmiMomInventoryQualityStatus.Quarantine => "قرنطینه",
                    UmiMomInventoryQualityStatus.Released => "آزادشده",
                    _ => "مردود"
                };
                db.InventoryMovements.Add(new UmiMomInventoryMovement { ProjectId = projectId, LotId = lot.Id,
                    MovementType = UmiMomInventoryMovementType.QualityStatusChange, Quantity = null,
                    ReferenceCode = reference, Notes = $"{previousLabel} ← {currentLabel}: {notes}" });
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { lot.Id, qualityStatus = lot.QualityStatus.ToString().ToUpperInvariant(),
                    referenceCode = reference, lot.OnHandQuantity, lot.ReservedQuantity });
            });

        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/inventory/lots/{lotId:guid}/movements",
            async (Guid projectId, Guid lotId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.InventoryLots.AnyAsync(x => x.ProjectId == projectId && x.Id == lotId, ct))
                    return Results.NotFound();
                var movements = await db.InventoryMovements.AsNoTracking().Where(x => x.ProjectId == projectId && x.LotId == lotId)
                    .OrderBy(x => x.OccurredAtUtc).Select(x => new {
                        x.Id, movementType = x.MovementType.ToString().ToUpperInvariant(),
                        x.Quantity, occurredOnJalali = UmiMomJalaliDate.Format(DateOnly.FromDateTime(x.OccurredAtUtc)),
                        x.ReferenceCode, x.Notes
                    }).ToListAsync(ct);
                return Results.Ok(movements);
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/mrp/net-requirements",
            async (Guid projectId, UmiMomMrpNetRequirementsRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                if (request.OutputQuantity is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveOnJalali, out var effectiveAt))
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["mrp"] = ["مقدار تولید و تاریخ شمسی معتبر نیست."] });
                var product = await db.EngineeringItems.AsNoTracking().SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ProductItemId && x.IsActive &&
                    (x.ItemType == UmiMomEngineeringItemType.SemiFinished || x.ItemType == UmiMomEngineeringItemType.FinishedProduct), ct);
                if (product is null) return Results.NotFound();
                var bom = await db.EngineeringBoms.AsNoTracking().Where(x => x.ProjectId == projectId &&
                        x.ProductItemId == product.Id && x.Status == UmiMomEngineeringBomStatus.Approved &&
                        x.EffectiveFrom <= effectiveAt)
                    .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync(ct);
                if (bom is null) return Results.Conflict(new { error = "no_approved_bom_for_mrp_date" });
                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .ToDictionaryAsync(x => x.Id, ct);
                var grossRequirements = new Dictionary<Guid, decimal>();
                var success = await UmiMomBomExplosionCalculator.ExplodeAsync(db, projectId, bom,
                    request.OutputQuantity.Value, effectiveAt, items, grossRequirements, new HashSet<Guid>(), 0, ct);
                if (!success) return Results.Conflict(new { error = "engineering_bom_cycle_or_depth_limit" });
                var requiredIds = grossRequirements.Keys.ToArray();
                var lots = await db.InventoryLots.AsNoTracking().Where(x => x.ProjectId == projectId &&
                        requiredIds.Contains(x.ItemId) && x.QualityStatus == UmiMomInventoryQualityStatus.Released &&
                        x.ReceivedOn <= effectiveAt && (x.ExpiresOn == null || x.ExpiresOn >= effectiveAt))
                    .OrderBy(x => x.ReceivedOn).ThenBy(x => x.LotCode).ToListAsync(ct);
                var availableByItem = lots.GroupBy(x => x.ItemId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.OnHandQuantity - x.ReservedQuantity));
                var rows = grossRequirements.OrderBy(x => items[x.Key].Code).Select(x => {
                    var available = availableByItem.GetValueOrDefault(x.Key);
                    var shortage = Math.Max(0m, x.Value - available);
                    return new {
                        itemId = x.Key, code = items[x.Key].Code, name = items[x.Key].Name, unitCode = items[x.Key].UnitCode,
                        grossRequirement = decimal.Round(x.Value, 6, MidpointRounding.AwayFromZero),
                        availableReleasedQuantity = decimal.Round(available, 6, MidpointRounding.AwayFromZero),
                        netShortage = decimal.Round(shortage, 6, MidpointRounding.AwayFromZero),
                        suggestedPurchaseQuantity = decimal.Round(shortage, 6, MidpointRounding.AwayFromZero),
                        eligibleLots = lots.Where(lot => lot.ItemId == x.Key).Select(lot => new {
                            lot.Id, lot.LotCode, lot.WarehouseCode,
                            availableQuantity = lot.OnHandQuantity - lot.ReservedQuantity,
                            receivedOnJalali = UmiMomJalaliDate.Format(lot.ReceivedOn),
                            expiresOnJalali = lot.ExpiresOn.HasValue ? UmiMomJalaliDate.Format(lot.ExpiresOn.Value) : null
                        }).ToArray()
                    };
                }).ToArray();
                return Results.Ok(new {
                    productItemId = product.Id, product.Code, product.Name,
                    bomId = bom.Id, bomVersion = bom.Version,
                    request.OutputQuantity, effectiveOnJalali = UmiMomJalaliDate.Format(effectiveAt),
                    isMaterialFeasible = rows.All(x => x.netShortage == 0m),
                    totalShortageLines = rows.Count(x => x.netShortage > 0m),
                    requirements = rows
                });
            });

        endpoints.MapGet("/api/umi-mom/projects/{projectId:guid}/inventory/reservations",
            async (Guid projectId, Guid? productItemId, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var query = db.MaterialReservations.AsNoTracking()
                    .Where(x => x.ProjectId == projectId && x.IsActive);
                if (productItemId.HasValue) query = query.Where(x => x.ProductItemId == productItemId.Value);
                var rows = await query.OrderBy(x => x.CreatedAtUtc).ToListAsync(ct);
                var itemIds = rows.Select(x => x.ItemId).Distinct().ToArray();
                var lotIds = rows.Select(x => x.LotId).Distinct().ToArray();
                var items = await db.EngineeringItems.AsNoTracking()
                    .Where(x => x.ProjectId == projectId && itemIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                var lots = await db.InventoryLots.AsNoTracking()
                    .Where(x => x.ProjectId == projectId && lotIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                return Results.Ok(rows.Select(x => new
                {
                    x.Id, x.ReservationBatchId, x.ProjectId, x.ProductItemId, x.ItemId,
                    itemCode = items.GetValueOrDefault(x.ItemId)?.Code ?? "",
                    x.LotId, lotCode = lots.GetValueOrDefault(x.LotId)?.LotCode ?? "",
                    x.ReferenceCode, x.Quantity, x.CreatedAtUtc
                }).ToArray());
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/inventory/reservations",
            async (Guid projectId, UmiMomMaterialReservationRequest request, UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var referenceCode = (request.ReferenceCode ?? "").Trim().ToUpperInvariant();
                if (request.OutputQuantity is null or <= 0m or > 999999999999m ||
                    !UmiMomJalaliDate.TryParse(request.EffectiveOnJalali, out var effectiveAt) ||
                    referenceCode.Length is < 1 or > 100)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["reservation"] = ["Reservation quantity, effective date, and reference code are required."] });

                var product = await db.EngineeringItems.SingleOrDefaultAsync(x => x.ProjectId == projectId &&
                    x.Id == request.ProductItemId && x.IsActive &&
                    (x.ItemType == UmiMomEngineeringItemType.SemiFinished || x.ItemType == UmiMomEngineeringItemType.FinishedProduct), ct);
                if (product is null) return Results.NotFound();
                var bom = await db.EngineeringBoms.AsNoTracking().Where(x => x.ProjectId == projectId &&
                        x.ProductItemId == product.Id && x.Status == UmiMomEngineeringBomStatus.Approved &&
                        x.EffectiveFrom <= effectiveAt)
                    .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync(ct);
                if (bom is null) return Results.Conflict(new { error = "no_approved_bom_for_reservation_date" });

                var items = await db.EngineeringItems.AsNoTracking().Where(x => x.ProjectId == projectId)
                    .ToDictionaryAsync(x => x.Id, ct);
                var grossRequirements = new Dictionary<Guid, decimal>();
                var exploded = await UmiMomBomExplosionCalculator.ExplodeAsync(db, projectId, bom,
                    request.OutputQuantity.Value, effectiveAt, items, grossRequirements, new HashSet<Guid>(), 0, ct);
                if (!exploded) return Results.Conflict(new { error = "engineering_bom_cycle_or_depth_limit" });

                await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
                var requiredIds = grossRequirements.Keys.ToArray();
                var lots = await db.InventoryLots.Where(x => x.ProjectId == projectId &&
                        requiredIds.Contains(x.ItemId) && x.QualityStatus == UmiMomInventoryQualityStatus.Released &&
                        x.ReceivedOn <= effectiveAt && (x.ExpiresOn == null || x.ExpiresOn >= effectiveAt))
                    .OrderBy(x => x.ReceivedOn).ThenBy(x => x.LotCode).ToListAsync(ct);
                var availableByItem = lots.GroupBy(x => x.ItemId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.OnHandQuantity - x.ReservedQuantity));
                var shortages = grossRequirements.Where(x => availableByItem.GetValueOrDefault(x.Key) < x.Value)
                    .Select(x => new
                    {
                        itemId = x.Key,
                        code = items[x.Key].Code,
                        requiredQuantity = decimal.Round(x.Value, 6, MidpointRounding.AwayFromZero),
                        availableQuantity = decimal.Round(availableByItem.GetValueOrDefault(x.Key), 6, MidpointRounding.AwayFromZero),
                        shortage = decimal.Round(x.Value - availableByItem.GetValueOrDefault(x.Key), 6, MidpointRounding.AwayFromZero)
                    }).ToArray();
                if (shortages.Length > 0)
                    return Results.Conflict(new { error = "insufficient_released_inventory", shortages });

                var batchId = Guid.NewGuid();
                var allocations = new List<object>();
                foreach (var requirement in grossRequirements.OrderBy(x => items[x.Key].Code, StringComparer.Ordinal))
                {
                    var remaining = requirement.Value;
                    foreach (var lot in lots.Where(x => x.ItemId == requirement.Key))
                    {
                        var available = lot.OnHandQuantity - lot.ReservedQuantity;
                        if (available <= 0m || remaining <= 0m) continue;
                        var quantity = Math.Min(available, remaining);
                        lot.ReservedQuantity += quantity;
                        var reservation = new UmiMomMaterialReservation
                        {
                            ReservationBatchId = batchId,
                            ProjectId = projectId,
                            ProductItemId = product.Id,
                            ItemId = requirement.Key,
                            LotId = lot.Id,
                            ReferenceCode = referenceCode,
                            Quantity = quantity
                        };
                        db.MaterialReservations.Add(reservation);
                        db.InventoryMovements.Add(new UmiMomInventoryMovement
                        {
                            ProjectId = projectId,
                            LotId = lot.Id,
                            MovementType = UmiMomInventoryMovementType.Reservation,
                            Quantity = quantity,
                            ReferenceCode = referenceCode,
                            Notes = "Material reserved for the approved production BOM."
                        });
                        allocations.Add(new
                        {
                            reservationId = reservation.Id,
                            itemId = requirement.Key,
                            itemCode = items[requirement.Key].Code,
                            lotId = lot.Id,
                            lotCode = lot.LotCode,
                            warehouseCode = lot.WarehouseCode,
                            quantity
                        });
                        remaining -= quantity;
                    }
                    if (remaining > 0m)
                        return Results.Conflict(new { error = "inventory_changed_during_reservation" });
                }

                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return Results.Created($"/api/umi-mom/projects/{projectId}/inventory/reservations/{batchId}",
                    new
                    {
                        reservationBatchId = batchId,
                        referenceCode,
                        productItemId = product.Id,
                        product.Code,
                        request.OutputQuantity,
                        effectiveOnJalali = UmiMomJalaliDate.Format(effectiveAt),
                        reservations = allocations
                    });
            });

        endpoints.MapPost("/api/umi-mom/projects/{projectId:guid}/inventory/reservations/{reservationBatchId:guid}/release",
            async (Guid projectId, Guid reservationBatchId, UmiMomMaterialReservationReleaseRequest request,
                UmiMomDbContext db, CancellationToken ct) =>
            {
                if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
                var referenceCode = (request.ReferenceCode ?? "").Trim().ToUpperInvariant();
                var notes = (request.Notes ?? "").Trim();
                if (referenceCode.Length is < 1 or > 100 || notes.Length > 1000)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["release"] = ["Release reference code is required and notes must be at most 1000 characters."] });

                await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
                var reservations = await db.MaterialReservations.Where(x => x.ProjectId == projectId &&
                    x.ReservationBatchId == reservationBatchId && x.IsActive).ToListAsync(ct);
                if (reservations.Count == 0) return Results.NotFound();
                var lotIds = reservations.Select(x => x.LotId).Distinct().ToArray();
                var lots = await db.InventoryLots.Where(x => x.ProjectId == projectId && lotIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);
                foreach (var reservation in reservations)
                {
                    if (!lots.TryGetValue(reservation.LotId, out var lot) || lot.ReservedQuantity < reservation.Quantity)
                        return Results.Conflict(new { error = "reservation_inventory_balance_mismatch" });
                    lot.ReservedQuantity -= reservation.Quantity;
                    reservation.IsActive = false;
                    reservation.ReleasedAtUtc = DateTime.UtcNow;
                    db.InventoryMovements.Add(new UmiMomInventoryMovement
                    {
                        ProjectId = projectId,
                        LotId = lot.Id,
                        MovementType = UmiMomInventoryMovementType.ReservationRelease,
                        Quantity = reservation.Quantity,
                        ReferenceCode = referenceCode,
                        Notes = notes
                    });
                }
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return Results.Ok(new
                {
                    reservationBatchId,
                    releasedCount = reservations.Count,
                    releasedQuantity = reservations.Sum(x => x.Quantity),
                    referenceCode
                });
            });
        return endpoints;
    }
}
