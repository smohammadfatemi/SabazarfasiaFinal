using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public sealed class LotTraceModel(PortalDbContext db) : PageModel
{
    public sealed record MovementRow(DateTime OccurredAtUtc, InventoryMovementType Type,
        decimal Quantity, string Unit, string LocationName, string? ReferenceNumber, string? Notes);

    public InventoryLot Lot { get; private set; } = null!;
    public InventoryItem Item { get; private set; } = null!;
    public IReadOnlyList<MovementRow> Movements { get; private set; } = [];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(long lotId)
    {
        if (db.CurrentCompanyId is not > 0 || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var membership = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive);
        if (!membership) return Forbid();

        Lot = await db.InventoryLots.AsNoTracking().SingleOrDefaultAsync(x => x.Id == lotId)
            ?? throw new KeyNotFoundException("Inventory lot not found.");
        Item = await db.InventoryItems.AsNoTracking().SingleAsync(x => x.Id == Lot.InventoryItemId);
        Movements = await (
            from movement in db.InventoryMovements.AsNoTracking()
            join location in db.WarehouseLocations.AsNoTracking()
                on new { movement.CompanyId, Id = movement.WarehouseLocationId } equals new { location.CompanyId, location.Id }
            where movement.InventoryLotId == lotId
            orderby movement.OccurredAtUtc descending, movement.Id descending
            select new MovementRow(movement.OccurredAtUtc, movement.Type, movement.Quantity,
                Item.Unit, location.Name, movement.ReferenceNumber, movement.Notes))
            .ToListAsync();
        return Page();
    }
}