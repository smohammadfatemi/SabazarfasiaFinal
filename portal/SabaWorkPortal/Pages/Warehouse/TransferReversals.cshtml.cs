using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public sealed class TransferReversalsModel(PortalDbContext db) : PageModel
{
    public sealed record TransferRow(
        long Id, string Reference, string Sku, string ItemName, string LotCode,
        string SourceLocation, string DestinationLocation, decimal Quantity,
        decimal ReversedQuantity, decimal DestinationLayerRemaining,
        decimal ReversibleQuantity, string CurrencyCode, DateTime CreatedAtUtc);

    public IReadOnlyList<TransferRow> Transfers { get; private set; } = [];

    [BindProperty] public long OriginalTransferLineId { get; set; }
    [BindProperty] public decimal ReversalQuantity { get; set; }
    [BindProperty] public string ReversalIdempotencyKey { get; set; } = "";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> ActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private bool CanReverse(string? role)
        => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager";

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !CanReverse(role)) return Forbid();
        await LoadTransfersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostReverseAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !CanReverse(role)) return Forbid();

        var companyId = db.CurrentCompanyId!.Value;
        var key = (ReversalIdempotencyKey ?? "").Trim();
        if (OriginalTransferLineId <= 0 || ReversalQuantity <= 0m ||
            ReversalQuantity != decimal.Round(ReversalQuantity, 6) ||
            key.Length is < 32 or > 80 || !Guid.TryParse(key, out _))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات برگشت معتبر نیست.");
            await LoadTransfersAsync();
            return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var original = await db.InventoryValuationTransferLines
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == OriginalTransferLineId);
        if (original is null)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "ردیف انتقال اصلی پیدا نشد.");
            await LoadTransfersAsync();
            return Page();
        }

        var duplicateKey = await db.InventoryValuationTransferReversals.AnyAsync(x =>
            x.CompanyId == companyId && x.OriginalTransferLineId == original.Id &&
            x.IdempotencyKey == key);
        if (duplicateKey)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "این درخواست برگشت قبلاً ثبت شده است.");
            await LoadTransfersAsync();
            return Page();
        }

        var originalSourceMovement = await db.InventoryMovements.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == original.SourceMovementId);
        var originalDestinationMovement = await db.InventoryMovements.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == original.DestinationMovementId);
        var originalSourceLayer = await db.InventoryValuationLayers.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == original.SourceValuationLayerId);
        var originalDestinationLayer = await db.InventoryValuationLayers.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == original.DestinationValuationLayerId);

        if (originalSourceMovement is null || originalDestinationMovement is null ||
            originalSourceLayer is null || originalDestinationLayer is null ||
            originalSourceMovement.Type != InventoryMovementType.Issue ||
            originalDestinationMovement.Type != InventoryMovementType.Receipt ||
            originalSourceMovement.ReferenceNumber != original.TransferReference ||
            originalDestinationMovement.ReferenceNumber != original.TransferReference ||
            originalSourceMovement.Quantity != original.Quantity ||
            originalDestinationMovement.Quantity != original.Quantity ||
            originalSourceMovement.WarehouseLocationId == originalDestinationMovement.WarehouseLocationId ||
            originalSourceMovement.InventoryItemId != originalDestinationMovement.InventoryItemId ||
            originalSourceMovement.InventoryLotId is null ||
            originalSourceMovement.InventoryLotId != originalDestinationMovement.InventoryLotId ||
            originalSourceLayer.InventoryLotId != originalSourceMovement.InventoryLotId ||
            originalDestinationLayer.InventoryLotId != originalSourceMovement.InventoryLotId ||
            originalSourceLayer.InventoryItemId != originalSourceMovement.InventoryItemId ||
            originalDestinationLayer.InventoryItemId != originalSourceMovement.InventoryItemId ||
            originalDestinationLayer.UnitCost != original.UnitCostSnapshot ||
            originalDestinationLayer.CurrencyCode != original.CurrencyCode ||
            originalSourceLayer.WarehouseLocationId != originalSourceMovement.WarehouseLocationId ||
            originalDestinationLayer.WarehouseLocationId != originalDestinationMovement.WarehouseLocationId)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "پیوندهای فیزیکی و مالی انتقال اصلی سازگار نیستند؛ برگشت متوقف شد.");
            await LoadTransfersAsync();
            return Page();
        }

        var lotId = originalDestinationMovement.InventoryLotId!.Value;
        var itemId = originalDestinationMovement.InventoryItemId;
        var destinationLocationId = originalDestinationMovement.WarehouseLocationId;
        var sourceLocationId = originalSourceMovement.WarehouseLocationId;
        var lot = await db.InventoryLots.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == lotId && x.InventoryItemId == itemId);
        if (lot is null || lot.QualityStatus != InventoryLotQualityStatus.Released)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "بچ مقصد باید در وضعیت آزادشده کنترل کیفیت باشد.");
            await LoadTransfersAsync();
            return Page();
        }

        var locationFree = await GetLocationFreeBalanceAsync(companyId, itemId, destinationLocationId);
        var lotOnHand = await GetLotOnHandAsync(companyId, itemId, destinationLocationId, lotId);
        var productionReserved = await db.ProductionMaterialReservations
            .Where(x => x.CompanyId == companyId && x.ComponentItemId == itemId &&
                        x.WarehouseLocationId == destinationLocationId && x.InventoryLotId == lotId &&
                        x.Status == ProductionMaterialReservationStatus.Active)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var lotFree = lotOnHand - productionReserved;

        if (ReversalQuantity > locationFree || ReversalQuantity > lotFree)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "موجودی آزاد فیزیکی بچ در محل مقصد برای برگشت کافی نیست؛ ممکن است کالا مصرف یا رزرو شده باشد.");
            await LoadTransfersAsync();
            return Page();
        }

        var previouslyReversed = await db.InventoryValuationTransferReversals
            .Where(x => x.CompanyId == companyId && x.OriginalTransferLineId == original.Id)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;

        InventoryValuationTransferReversalPlan plan;
        try
        {
            plan = InventoryValuationTransferReversalPlanner.Plan(
                original, previouslyReversed, originalDestinationLayer.RemainingQuantity,
                ReversalQuantity, false);
            if (originalSourceLayer.RemainingQuantity + ReversalQuantity > originalSourceLayer.OriginalQuantity)
                throw new InvalidOperationException("مانده لایه بهای مبدأ پس از برگشت از مقدار اولیه آن بیشتر می‌شود.");
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadTransfersAsync();
            return Page();
        }

        var reversalReference = "TRR-" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var now = DateTime.UtcNow;
        var issue = new InventoryMovement
        {
            CompanyId = companyId, InventoryItemId = itemId, InventoryLotId = lotId,
            WarehouseLocationId = destinationLocationId, Type = InventoryMovementType.Issue,
            Quantity = plan.Quantity, ReferenceNumber = reversalReference,
            Notes = "Transfer reversal " + original.TransferReference,
            CreatedByUserId = UserId, OccurredAtUtc = now
        };
        var receipt = new InventoryMovement
        {
            CompanyId = companyId, InventoryItemId = itemId, InventoryLotId = lotId,
            WarehouseLocationId = sourceLocationId, Type = InventoryMovementType.Receipt,
            Quantity = plan.Quantity, ReferenceNumber = reversalReference,
            Notes = "Transfer reversal " + original.TransferReference,
            CreatedByUserId = UserId, OccurredAtUtc = now
        };

        originalDestinationLayer.RemainingQuantity -= plan.Quantity;
        originalSourceLayer.RemainingQuantity += plan.Quantity;
        db.InventoryMovements.AddRange(issue, receipt);
        await db.SaveChangesAsync();

        db.InventoryValuationAllocations.Add(new InventoryValuationAllocation
        {
            CompanyId = companyId, InventoryValuationLayerId = originalDestinationLayer.Id,
            InventoryMovementId = issue.Id, Quantity = plan.Quantity,
            UnitCostSnapshot = plan.UnitCost, ExtendedCost = plan.ExtendedCost,
            CurrencyCode = plan.CurrencyCode,
            ValuationMethod = originalDestinationLayer.ValuationMethod,
            AllocatedAtUtc = now, CreatedByUserId = UserId
        });
        db.InventoryValuationTransferReversals.Add(new InventoryValuationTransferReversal
        {
            CompanyId = companyId, OriginalTransferLineId = original.Id,
            IdempotencyKey = key, ReversalReference = reversalReference,
            SourceMovementId = issue.Id, DestinationMovementId = receipt.Id,
            SourceValuationLayerId = originalDestinationLayer.Id,
            DestinationValuationLayerId = originalSourceLayer.Id,
            Quantity = plan.Quantity, UnitCostSnapshot = plan.UnitCost,
            ExtendedCost = plan.ExtendedCost, CurrencyCode = plan.CurrencyCode,
            CreatedAtUtc = now, CreatedByUserId = UserId
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = "برگشت انتقال همراه با اصلاح موجودی و لایه‌های بهای تمام‌شده ثبت شد.";
        return RedirectToPage();
    }

    private async Task<decimal> GetLocationFreeBalanceAsync(int companyId, int itemId, int locationId)
    {
        var inbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId &&
            x.InventoryItemId == itemId && x.WarehouseLocationId == locationId &&
            (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var outbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId &&
            x.InventoryItemId == itemId && x.WarehouseLocationId == locationId &&
            (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var reserved = await db.InventoryReservations.Where(x => x.CompanyId == companyId &&
            x.InventoryItemId == itemId && x.WarehouseLocationId == locationId &&
            x.Status == InventoryReservationStatus.Active).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        return inbound - outbound - reserved;
    }

    private async Task<decimal> GetLotOnHandAsync(int companyId, int itemId, int locationId, long lotId)
    {
        var inbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId &&
            x.InventoryItemId == itemId && x.WarehouseLocationId == locationId && x.InventoryLotId == lotId &&
            (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var outbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId &&
            x.InventoryItemId == itemId && x.WarehouseLocationId == locationId && x.InventoryLotId == lotId &&
            (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        return inbound - outbound;
    }

    private async Task LoadTransfersAsync()
    {
        var companyId = db.CurrentCompanyId!.Value;
        var lines = await db.InventoryValuationTransferLines.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync();
        if (lines.Count == 0) { Transfers = []; return; }

        var movementIds = lines.SelectMany(x => new[] { x.SourceMovementId, x.DestinationMovementId }).Distinct().ToArray();
        var movements = await db.InventoryMovements.AsNoTracking()
            .Where(x => x.CompanyId == companyId && movementIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var layerIds = lines.SelectMany(x => new[] { x.DestinationValuationLayerId }).Distinct().ToArray();
        var layers = await db.InventoryValuationLayers.AsNoTracking()
            .Where(x => x.CompanyId == companyId && layerIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var itemIds = movements.Values.Select(x => x.InventoryItemId).Distinct().ToArray();
        var locationIds = movements.Values.Select(x => x.WarehouseLocationId).Distinct().ToArray();
        var lotIds = movements.Values.Where(x => x.InventoryLotId.HasValue).Select(x => x.InventoryLotId!.Value).Distinct().ToArray();
        var items = await db.InventoryItems.AsNoTracking().Where(x => x.CompanyId == companyId && itemIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.CompanyId == companyId && locationIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var lots = await db.InventoryLots.AsNoTracking().Where(x => x.CompanyId == companyId && lotIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var reversed = await db.InventoryValuationTransferReversals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && lines.Select(l => l.Id).Contains(x.OriginalTransferLineId))
            .GroupBy(x => x.OriginalTransferLineId).Select(g => new { Id = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);

        Transfers = lines.Where(x => movements.ContainsKey(x.SourceMovementId) &&
                movements.ContainsKey(x.DestinationMovementId) && layers.ContainsKey(x.DestinationValuationLayerId))
            .Select(x =>
            {
                var source = movements[x.SourceMovementId];
                var destination = movements[x.DestinationMovementId];
                var lotId = destination.InventoryLotId ?? 0;
                var reversedQuantity = reversed.GetValueOrDefault(x.Id, 0m);
                var remaining = Math.Max(0m, x.Quantity - reversedQuantity);
                var layerRemaining = layers[x.DestinationValuationLayerId].RemainingQuantity;
                var reversible = Math.Min(remaining, layerRemaining);
                return new TransferRow(x.Id, x.TransferReference,
                    items.GetValueOrDefault(source.InventoryItemId)?.Sku ?? "",
                    items.GetValueOrDefault(source.InventoryItemId)?.Name ?? "",
                    lots.GetValueOrDefault(lotId)?.LotCode ?? "",
                    locations.GetValueOrDefault(source.WarehouseLocationId)?.Name ?? "",
                    locations.GetValueOrDefault(destination.WarehouseLocationId)?.Name ?? "",
                    x.Quantity, reversedQuantity, layerRemaining, reversible,
                    x.CurrencyCode, x.CreatedAtUtc);
            })
            .Where(x => x.ReversibleQuantity > 0m)
            .ToList();
    }
}
