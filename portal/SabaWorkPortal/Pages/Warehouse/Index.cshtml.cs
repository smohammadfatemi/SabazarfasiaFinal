using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<InventoryBalanceRow> Balances { get; private set; } = [];
    public IReadOnlyList<InventoryMovementRow> RecentMovements { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public string Sku { get; set; } = "";
    [BindProperty] public string ItemName { get; set; } = "";
    [BindProperty] public string Unit { get; set; } = "عدد";
    [BindProperty] public decimal ReorderPoint { get; set; }
    [BindProperty] public string LocationCode { get; set; } = "";
    [BindProperty] public string LocationName { get; set; } = "";
    [BindProperty] public string? LocationDescription { get; set; }
    [BindProperty] public int InventoryItemId { get; set; }
    [BindProperty] public int WarehouseLocationId { get; set; }
    [BindProperty] public InventoryMovementType MovementType { get; set; }
    [BindProperty] public decimal Quantity { get; set; }
    [BindProperty] public string? ReferenceNumber { get; set; }
    [BindProperty] public string? MovementNotes { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> HasActiveMembershipAsync()
        => db.CurrentCompanyId is > 0
            && !string.IsNullOrWhiteSpace(UserId)
            && await db.CompanyMemberships.AnyAsync(x =>
                x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive);

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();
        await LoadAsync();
        Notice = TempData["Notice"] as string;
        return Page();
    }

    private async Task LoadAsync()
    {
        Items = await db.InventoryItems.AsNoTracking().OrderBy(x => x.Name).Take(500).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().OrderBy(x => x.Name).Take(200).ToListAsync();
        var totals = await db.InventoryMovements.AsNoTracking()
            .GroupBy(x => new { x.InventoryItemId, x.WarehouseLocationId })
            .Select(g => new {
                g.Key.InventoryItemId, g.Key.WarehouseLocationId,
                Balance = g.Sum(x => x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.CountIncrease ? x.Quantity : -x.Quantity)
            }).ToListAsync();
        var itemMap = Items.ToDictionary(x => x.Id);
        var locationMap = Locations.ToDictionary(x => x.Id);
        Balances = totals.Where(x => itemMap.ContainsKey(x.InventoryItemId) && locationMap.ContainsKey(x.WarehouseLocationId))
            .Select(x => new InventoryBalanceRow(x.InventoryItemId, itemMap[x.InventoryItemId].Name,
                x.WarehouseLocationId, locationMap[x.WarehouseLocationId].Name, x.Balance,
                itemMap[x.InventoryItemId].Unit, itemMap[x.InventoryItemId].ReorderPoint))
            .OrderBy(x => x.ItemName).ThenBy(x => x.LocationName).ToList();
        RecentMovements = await (
            from movement in db.InventoryMovements.AsNoTracking()
            join item in db.InventoryItems.AsNoTracking()
                on new { movement.CompanyId, movement.InventoryItemId } equals new { item.CompanyId, InventoryItemId = item.Id }
            join location in db.WarehouseLocations.AsNoTracking()
                on new { movement.CompanyId, movement.WarehouseLocationId } equals new { location.CompanyId, WarehouseLocationId = location.Id }
            orderby movement.OccurredAtUtc descending
            select new InventoryMovementRow(item.Sku, item.Name, location.Name, movement.Type,
                movement.Quantity, movement.ReferenceNumber, movement.OccurredAtUtc, movement.CreatedByUserId)
        ).Take(50).ToListAsync();
    }

    public async Task<IActionResult> OnPostCreateItemAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();
        Sku = (Sku ?? "").Trim().ToUpperInvariant();
        ItemName = (ItemName ?? "").Trim();
        Unit = (Unit ?? "").Trim();
        if (Sku.Length is < 2 or > 64 || ItemName.Length is < 2 or > 200
            || Unit.Length is < 1 or > 30 || ReorderPoint < 0 || ReorderPoint > 999999999m) return BadRequest();
        if (await db.InventoryItems.AnyAsync(x => x.Sku == Sku))
        {
            TempData["Notice"] = "این کد کالا قبلاً در شرکت فعال ثبت شده است.";
            return RedirectToPage();
        }
        db.InventoryItems.Add(new InventoryItem { Sku = Sku, Name = ItemName, Unit = Unit, ReorderPoint = ReorderPoint });
        await db.SaveChangesAsync();
        TempData["Notice"] = "کالای جدید با موفقیت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateLocationAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();
        LocationCode = (LocationCode ?? "").Trim().ToUpperInvariant();
        LocationName = (LocationName ?? "").Trim();
        LocationDescription = string.IsNullOrWhiteSpace(LocationDescription) ? null : LocationDescription.Trim();
        if (LocationCode.Length is < 2 or > 32 || LocationName.Length is < 2 or > 120 || LocationDescription?.Length > 500) return BadRequest();
        if (await db.WarehouseLocations.AnyAsync(x => x.Code == LocationCode))
        {
            TempData["Notice"] = "این کد انبار قبلاً در شرکت فعال ثبت شده است.";
            return RedirectToPage();
        }
        db.WarehouseLocations.Add(new WarehouseLocation { Code = LocationCode, Name = LocationName, Description = LocationDescription });
        await db.SaveChangesAsync();
        TempData["Notice"] = "محل نگهداری جدید ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRegisterMovementAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();
        ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceNumber) ? null : ReferenceNumber.Trim();
        MovementNotes = string.IsNullOrWhiteSpace(MovementNotes) ? null : MovementNotes.Trim();
        if (InventoryItemId <= 0 || WarehouseLocationId <= 0 || !Enum.IsDefined(MovementType)
            || Quantity <= 0 || Quantity > 999999999m || ReferenceNumber?.Length > 80 || MovementNotes?.Length > 1000)
            return BadRequest();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var itemExists = await db.InventoryItems.AnyAsync(x => x.Id == InventoryItemId && x.IsActive);
        var locationExists = await db.WarehouseLocations.AnyAsync(x => x.Id == WarehouseLocationId && x.IsActive);
        if (!itemExists || !locationExists) return NotFound();

        var currentBalance = await db.InventoryMovements
            .Where(x => x.InventoryItemId == InventoryItemId && x.WarehouseLocationId == WarehouseLocationId)
            .SumAsync(x => (decimal?)(x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.CountIncrease ? x.Quantity : -x.Quantity)) ?? 0m;
        if ((MovementType is InventoryMovementType.Issue or InventoryMovementType.CountDecrease) && Quantity > currentBalance)
        {
            await transaction.RollbackAsync();
            TempData["Notice"] = $"موجودی کافی نیست. موجودی فعلی: {currentBalance:N3}";
            return RedirectToPage();
        }

        db.InventoryMovements.Add(new InventoryMovement {
            InventoryItemId = InventoryItemId, WarehouseLocationId = WarehouseLocationId,
            Type = MovementType, Quantity = Quantity, ReferenceNumber = ReferenceNumber,
            Notes = MovementNotes, CreatedByUserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = "گردش انبار ثبت شد؛ سوابق قبلی قابل ویرایش یا حذف نیستند.";
        return RedirectToPage();
    }

    public sealed record InventoryMovementRow(string Sku, string ItemName, string LocationName, InventoryMovementType Type, decimal Quantity, string? ReferenceNumber, DateTime OccurredAtUtc, string CreatedByUserId);

    public sealed record InventoryBalanceRow(int InventoryItemId, string ItemName, int WarehouseLocationId,
        string LocationName, decimal Quantity, string Unit, decimal ReorderPoint);
}