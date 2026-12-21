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
    public sealed record QualityReviewRow(DateTime OccurredAt, string UserId, string ActionKey, string Description);

    public InventoryLot Lot { get; private set; } = null!;
    public InventoryItem Item { get; private set; } = null!;
    public IReadOnlyList<MovementRow> Movements { get; private set; } = [];
    public IReadOnlyList<QualityReviewRow> QualityReviews { get; private set; } = [];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(long lotId)
    {
        if (db.CurrentCompanyId is not > 0 || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var companyId = db.CurrentCompanyId.Value;
        var membership = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId && x.UserId == UserId && x.IsActive);
        if (!membership) return Forbid();

        // The trace page is reached from a selected lot. A direct navigation without
        // an identifier should return the user to the lot register, not throw HTTP 500.
        if (lotId <= 0) return RedirectToPage("/Warehouse/Lots");

        var lot = await db.InventoryLots.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == lotId);
        if (lot is null) return NotFound();
        Lot = lot;

        var item = await db.InventoryItems.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == lot.InventoryItemId);
        if (item is null) return NotFound();
        Item = item;

        Movements = await (
            from movement in db.InventoryMovements.AsNoTracking()
            join location in db.WarehouseLocations.AsNoTracking()
                on new { movement.CompanyId, Id = movement.WarehouseLocationId } equals new { location.CompanyId, location.Id }
            where movement.CompanyId == companyId && movement.InventoryLotId == lotId
            orderby movement.OccurredAtUtc descending, movement.Id descending
            select new MovementRow(movement.OccurredAtUtc, movement.Type, movement.Quantity,
                Item.Unit, location.Name, movement.ReferenceNumber, movement.Notes))
            .ToListAsync();

        QualityReviews = await db.ActivityLogs.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EntityType == nameof(InventoryLot) &&
                        x.EntityId == lot.LotCode &&
                        (x.ActionKey == "inventory.lot.quality.released" || x.ActionKey == "inventory.lot.quality.rejected"))
            .OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
            .Select(x => new QualityReviewRow(x.OccurredAt, x.UserId, x.ActionKey, x.Description))
            .ToListAsync();
        return Page();
    }
}