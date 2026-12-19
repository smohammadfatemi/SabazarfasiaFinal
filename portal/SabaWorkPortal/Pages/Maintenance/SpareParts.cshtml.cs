using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class SparePartsModel(PortalDbContext db) : PageModel
{
    public sealed record WorkOrderOption(long Id, string Number, string AssetCode, string AssetName);
    public sealed record ItemOption(int Id, string Sku, string Name, string Unit);
    public sealed record LotOption(long Id, int ItemId, string LotCode, DateTime ReceivedAtUtc, DateTime? ExpiryDate, decimal UnitCost, string CurrencyCode);
    public sealed record LocationOption(int Id, string Code, string Name);
    public sealed record IssueRow(long WorkOrderId, string WorkOrderNumber, string ItemName, string LotCode, string LocationName, decimal Quantity, decimal UnitCost, string CurrencyCode, DateTime IssuedAtUtc);

    public IReadOnlyList<WorkOrderOption> WorkOrders { get; private set; } = [];
    public IReadOnlyList<ItemOption> Items { get; private set; } = [];
    public IReadOnlyList<LotOption> Lots { get; private set; } = [];
    public IReadOnlyList<LocationOption> Locations { get; private set; } = [];
    public IReadOnlyList<IssueRow> Issues { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public long WorkOrderId { get; set; }
    [BindProperty] public int ItemId { get; set; }
    [BindProperty] public long LotId { get; set; }
    [BindProperty] public int LocationId { get; set; }
    [BindProperty] public decimal Quantity { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() =>
        CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();

    private async Task<bool> CanIssueAsync()
    {
        var role = await RoleAsync();
        return User.IsInRole("SuperAdmin") ||
               role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "WarehouseStaff";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanIssueAsync()) return Forbid();
        Notice = TempData["MaintenanceNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostIssueAsync()
    {
        if (!await CanIssueAsync()) return Forbid();
        if (CompanyId <= 0 || Quantity <= 0 || Quantity > 999999999999m)
            return Invalid("Enter a valid positive issue quantity and select an active company.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var work = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x =>
            x.Id == WorkOrderId && x.Status == MaintenanceWorkOrderStatus.InProgress);
        var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == ItemId && x.IsActive);
        var lot = await db.InventoryLots.SingleOrDefaultAsync(x =>
            x.Id == LotId && x.InventoryItemId == ItemId &&
            x.QualityStatus == InventoryLotQualityStatus.Released);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x =>
            x.Id == LocationId && x.IsActive);

        if (work is null || item is null || lot is null || location is null)
            return Invalid("The work order, item, released lot, or warehouse location is invalid for this company.");

        var movements = await db.InventoryMovements
            .Where(x => x.InventoryItemId == item.Id && x.InventoryLotId != null)
            .ToListAsync();
        var reservations = await db.ProductionMaterialReservations
            .Where(x => x.ComponentItemId == item.Id &&
                        x.WarehouseLocationId == location.Id &&
                        x.Status == ProductionMaterialReservationStatus.Active)
            .ToListAsync();

        decimal Balance(long lotId, int locationId) =>
            movements.Where(x => x.InventoryLotId == lotId && x.WarehouseLocationId == locationId)
                .Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease
                    ? x.Quantity : -x.Quantity)
            - reservations.Where(x => x.InventoryLotId == lotId).Sum(x => x.Quantity);

        var balance = Balance(lot.Id, location.Id);
        if (Quantity > balance)
            return Invalid($"Insufficient available stock. Available: {balance:N3} {item.Unit}.");
        var releasedLots = await db.InventoryLots
            .Where(x => x.InventoryItemId == item.Id &&
                        x.QualityStatus == InventoryLotQualityStatus.Released)
            .ToListAsync();
        var available = releasedLots
            .Select(x => new { Lot = x, Balance = Balance(x.Id, location.Id) })
            .Where(x => x.Balance > 0).ToList();

        var policy = await db.CompanyCostingPolicies.AsNoTracking()
            .SingleOrDefaultAsync(x => x.IsActive);
        var picking = policy?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual;

        if (picking == InventoryPickingMethod.FIFO &&
            available.OrderBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id)
                .FirstOrDefault()?.Lot.Id != lot.Id)
            return Invalid("FIFO policy requires issuing from the oldest available released lot.");
        if (picking == InventoryPickingMethod.FEFO &&
            available.OrderBy(x => x.Lot.ExpiryDate ?? DateTime.MaxValue)
                .ThenBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id)
                .FirstOrDefault()?.Lot.Id != lot.Id)
            return Invalid("FEFO policy requires issuing from the earliest-expiry available released lot.");
        var now = DateTime.UtcNow;
        var movement = new InventoryMovement
        {
            InventoryItemId = item.Id,
            WarehouseLocationId = location.Id,
            InventoryLotId = lot.Id,
            Type = InventoryMovementType.Issue,
            Quantity = Quantity,
            ReferenceNumber = work.WorkOrderNumber,
            Notes = $"Maintenance spare-part issue for work order {work.WorkOrderNumber}",
            CreatedByUserId = UserId,
            OccurredAtUtc = now
        };

        db.InventoryMovements.Add(movement);
        await db.SaveChangesAsync();

        db.MaintenanceWorkOrderParts.Add(new MaintenanceWorkOrderPart
        {
            WorkOrderId = work.Id,
            InventoryItemId = item.Id,
            InventoryLotId = lot.Id,
            WarehouseLocationId = location.Id,
            InventoryMovementId = movement.Id,
            Quantity = Quantity,
            UnitCostSnapshot = lot.UnitCost,
            CurrencyCode = lot.CurrencyCode,
            IssuedAtUtc = now,
            IssuedByUserId = UserId
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["MaintenanceNotice"] =
            $"Issued {Quantity:N3} {item.Unit} of {item.Name} to work order {work.WorkOrderNumber}.";
        return RedirectToPage();
    }

    private IActionResult Invalid(string message)
    {
        TempData["MaintenanceNotice"] = message;
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        WorkOrders = await (from w in db.MaintenanceWorkOrders.AsNoTracking()
                            join a in db.MaintenanceAssets.AsNoTracking()
                                on new { w.CompanyId, Id = w.AssetId } equals new { a.CompanyId, Id = a.Id }
                            where w.Status == MaintenanceWorkOrderStatus.InProgress
                            orderby w.ScheduledAtUtc descending
                            select new WorkOrderOption(w.Id, w.WorkOrderNumber, a.AssetCode, a.Name))
            .Take(300).ToListAsync();

        Items = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Sku)
            .Select(x => new ItemOption(x.Id, x.Sku, x.Name, x.Unit))
            .Take(500).ToListAsync();

        Lots = await db.InventoryLots.AsNoTracking()
            .Where(x => x.QualityStatus == InventoryLotQualityStatus.Released)
            .OrderByDescending(x => x.ReceivedAtUtc)
            .Select(x => new LotOption(x.Id, x.InventoryItemId, x.LotCode,
                x.ReceivedAtUtc, x.ExpiryDate, x.UnitCost, x.CurrencyCode))
            .Take(1000).ToListAsync();

        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => new LocationOption(x.Id, x.Code, x.Name))
            .ToListAsync();

        Issues = await (from p in db.MaintenanceWorkOrderParts.AsNoTracking()
                        join w in db.MaintenanceWorkOrders.AsNoTracking()
                            on new { p.CompanyId, Id = p.WorkOrderId } equals new { w.CompanyId, Id = w.Id }
                        join i in db.InventoryItems.AsNoTracking()
                            on new { p.CompanyId, Id = p.InventoryItemId } equals new { i.CompanyId, Id = i.Id }
                        join l in db.InventoryLots.AsNoTracking()
                            on new { p.CompanyId, p.InventoryItemId, Id = p.InventoryLotId }
                            equals new { l.CompanyId, l.InventoryItemId, Id = l.Id }
                        join loc in db.WarehouseLocations.AsNoTracking()
                            on new { p.CompanyId, Id = p.WarehouseLocationId } equals new { loc.CompanyId, Id = loc.Id }
                        orderby p.IssuedAtUtc descending
                        select new IssueRow(p.WorkOrderId, w.WorkOrderNumber, i.Name, l.LotCode,
                            loc.Name, p.Quantity, p.UnitCostSnapshot, p.CurrencyCode, p.IssuedAtUtc))
            .Take(250).ToListAsync();
    }
}
