using System.Data;
using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record ItemStockRow(int ItemId, string Sku, string Name, string Unit, decimal OnHand, decimal ReorderPoint, bool IsLow);
    public sealed record LocationStockRow(string Sku, string ItemName, string LocationName, string Unit, decimal OnHand);
    public sealed record MovementRow(string? ReferenceNumber, string Sku, string ItemName, string LocationName, InventoryMovementType Type, decimal Quantity, DateTime OccurredAtUtc);

    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<ItemStockRow> ItemStocks { get; private set; } = [];
    public IReadOnlyList<LocationStockRow> LocationBalances { get; private set; } = [];
    public IReadOnlyList<MovementRow> RecentMovements { get; private set; } = [];
    public bool CanManageCatalog { get; private set; }
    public bool CanRecordMovement { get; private set; }
    public int LowStockCount => ItemStocks.Count(x => x.IsLow);
    public string? Notice { get; private set; }

    [BindProperty] public string ItemSku { get; set; } = "";
    [BindProperty] public string ItemName { get; set; } = "";
    [BindProperty] public string ItemUnit { get; set; } = "";
    [BindProperty] public decimal ItemReorderPoint { get; set; }

    [BindProperty] public string LocationCode { get; set; } = "";
    [BindProperty] public string LocationName { get; set; } = "";
    [BindProperty] public string? LocationDescription { get; set; }

    [BindProperty] public int MovementItemId { get; set; }
    [BindProperty] public int MovementLocationId { get; set; }
    [BindProperty] public InventoryMovementType MovementType { get; set; } = InventoryMovementType.Receipt;
    [BindProperty] public decimal MovementQuantity { get; set; }
    [BindProperty] public string? MovementReference { get; set; }
    [BindProperty] public string? MovementNotes { get; set; }

    [BindProperty] public int TransferItemId { get; set; }
    [BindProperty] public int SourceLocationId { get; set; }
    [BindProperty] public int DestinationLocationId { get; set; }
    [BindProperty] public decimal TransferQuantity { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> ActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0)
            return null;

        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role)
            .FirstOrDefaultAsync();
    }

    private bool IsCatalogManager(string? role)
        => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager";

    private bool IsMovementOperator(string? role)
        => IsCatalogManager(role) || role == "WarehouseStaff";

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null)
            return Forbid();

        SetPermissions(role);
        await LoadDataAsync();
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();

        SetPermissions(role);
        await LoadDataAsync();

        using var workbook = new XLWorkbook();
        var stock = workbook.Worksheets.Add("\u062e\u0644\u0627\u0635\u0647 \u0645\u0648\u062c\u0648\u062f\u06cc");
        var stockHeaders = new[] { "\u06a9\u062f \u06a9\u0627\u0644\u0627", "\u0646\u0627\u0645 \u06a9\u0627\u0644\u0627", "\u0648\u0627\u062d\u062f", "\u0645\u0648\u062c\u0648\u062f\u06cc \u06a9\u0644", "\u0646\u0642\u0637\u0647 \u0633\u0641\u0627\u0631\u0634", "\u0648\u0636\u0639\u06cc\u062a" };
        for (var column = 0; column < stockHeaders.Length; column++)
            stock.Cell(1, column + 1).Value = stockHeaders[column];

        for (var index = 0; index < ItemStocks.Count; index++)
        {
            var row = index + 2;
            var item = ItemStocks[index];
            stock.Cell(row, 1).Value = item.Sku;
            stock.Cell(row, 2).Value = item.Name;
            stock.Cell(row, 3).Value = item.Unit;
            stock.Cell(row, 4).Value = item.OnHand;
            stock.Cell(row, 5).Value = item.ReorderPoint;
            stock.Cell(row, 6).Value = item.IsLow ? "\u0646\u06cc\u0627\u0632\u0645\u0646\u062f \u062a\u0623\u0645\u06cc\u0646" : "\u0639\u0627\u062f\u06cc";
        }

        var locations = workbook.Worksheets.Add("\u0645\u0627\u0646\u062f\u0647 \u0645\u062d\u0644\u200c\u0647\u0627");
        var locationHeaders = new[] { "\u06a9\u062f \u06a9\u0627\u0644\u0627", "\u0646\u0627\u0645 \u06a9\u0627\u0644\u0627", "\u0645\u062d\u0644 \u0627\u0646\u0628\u0627\u0631", "\u0648\u0627\u062d\u062f", "\u0645\u0627\u0646\u062f\u0647" };
        for (var column = 0; column < locationHeaders.Length; column++)
            locations.Cell(1, column + 1).Value = locationHeaders[column];

        for (var index = 0; index < LocationBalances.Count; index++)
        {
            var row = index + 2;
            var item = LocationBalances[index];
            locations.Cell(row, 1).Value = item.Sku;
            locations.Cell(row, 2).Value = item.ItemName;
            locations.Cell(row, 3).Value = item.LocationName;
            locations.Cell(row, 4).Value = item.Unit;
            locations.Cell(row, 5).Value = item.OnHand;
        }

        var movements = workbook.Worksheets.Add("\u062f\u0641\u062a\u0631 \u06af\u0631\u062f\u0634");
        var movementHeaders = new[] { "\u0632\u0645\u0627\u0646 \u062b\u0628\u062a UTC", "\u0634\u0645\u0627\u0631\u0647 \u0645\u0631\u062c\u0639", "\u06a9\u062f \u06a9\u0627\u0644\u0627", "\u0646\u0627\u0645 \u06a9\u0627\u0644\u0627", "\u0645\u062d\u0644 \u0627\u0646\u0628\u0627\u0631", "\u0646\u0648\u0639 \u06af\u0631\u062f\u0634", "\u0645\u0642\u062f\u0627\u0631" };
        for (var column = 0; column < movementHeaders.Length; column++)
            movements.Cell(1, column + 1).Value = movementHeaders[column];

        for (var index = 0; index < RecentMovements.Count; index++)
        {
            var row = index + 2;
            var movement = RecentMovements[index];
            movements.Cell(row, 1).Value = movement.OccurredAtUtc;
            movements.Cell(row, 1).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
            movements.Cell(row, 2).Value = movement.ReferenceNumber ?? "";
            movements.Cell(row, 3).Value = movement.Sku;
            movements.Cell(row, 4).Value = movement.ItemName;
            movements.Cell(row, 5).Value = movement.LocationName;
            movements.Cell(row, 6).Value = movement.Type switch
            {
                InventoryMovementType.Receipt => "\u0648\u0631\u0648\u062f",
                InventoryMovementType.Issue => "\u062e\u0631\u0648\u062c",
                InventoryMovementType.AdjustmentIncrease => "\u0627\u0641\u0632\u0627\u06cc\u0634 \u0627\u0635\u0644\u0627\u062d\u06cc",
                _ => "\u06a9\u0627\u0647\u0634 \u0627\u0635\u0644\u0627\u062d\u06cc"
            };
            movements.Cell(row, 7).Value = movement.Quantity;
        }

        foreach (var sheet in workbook.Worksheets)
        {
            var used = sheet.RangeUsed();
            if (used is null) continue;
            used.Row(1).Style.Font.Bold = true;
            used.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
            used.SetAutoFilter();
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents(1, 60);
        }

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return File(output.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Saba-Warehouse-Report-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> OnPostCreateItemAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsCatalogManager(role))
            return Forbid();

        ItemSku = (ItemSku ?? "").Trim().ToUpperInvariant();
        ItemName = (ItemName ?? "").Trim();
        ItemUnit = (ItemUnit ?? "").Trim();

        if (ItemSku.Length is < 2 or > 64 || ItemName.Length is < 2 or > 200 ||
            ItemUnit.Length is < 1 or > 30 || ItemReorderPoint < 0m || ItemReorderPoint > 999999999999999m || ItemReorderPoint != decimal.Round(ItemReorderPoint, 3))
        {
            ModelState.AddModelError(string.Empty, "ÃšÂ©Ã˜Â¯Ã˜Å’ Ã™â€ Ã˜Â§Ã™â€¦Ã˜Å’ Ã™Ë†Ã˜Â§Ã˜Â­Ã˜Â¯ Ã›Å’Ã˜Â§ Ã™â€ Ã™â€šÃ˜Â·Ã™â€¡ Ã˜Â³Ã™ÂÃ˜Â§Ã˜Â±Ã˜Â´ ÃšÂ©Ã˜Â§Ã™â€žÃ˜Â§ Ã™â€¦Ã˜Â¹Ã˜ÂªÃ˜Â¨Ã˜Â± Ã™â€ Ã›Å’Ã˜Â³Ã˜Âª.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        if (await db.InventoryItems.AnyAsync(x => x.Sku == ItemSku))
        {
            ModelState.AddModelError(nameof(ItemSku), "Ã˜Â§Ã›Å’Ã™â€  ÃšÂ©Ã˜Â¯ ÃšÂ©Ã˜Â§Ã™â€žÃ˜Â§ Ã™â€šÃ˜Â¨Ã™â€žÃ˜Â§Ã™â€¹ Ã˜Â¯Ã˜Â± Ã˜Â´Ã˜Â±ÃšÂ©Ã˜Âª Ã™ÂÃ˜Â¹Ã˜Â§Ã™â€ž Ã˜Â«Ã˜Â¨Ã˜Âª Ã˜Â´Ã˜Â¯Ã™â€¡ Ã˜Â§Ã˜Â³Ã˜Âª.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        var item = new InventoryItem
        {
            Sku = ItemSku,
            Name = ItemName,
            Unit = ItemUnit,
            ReorderPoint = ItemReorderPoint,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.InventoryItems.Add(item);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.Entry(item).State = EntityState.Detached;
            ModelState.AddModelError(string.Empty, "Ã˜Â«Ã˜Â¨Ã˜Âª ÃšÂ©Ã˜Â§Ã™â€žÃ˜Â§ Ã˜Â§Ã™â€ Ã˜Â¬Ã˜Â§Ã™â€¦ Ã™â€ Ã˜Â´Ã˜Â¯Ã˜â€º ÃšÂ©Ã˜Â¯ ÃšÂ©Ã˜Â§Ã™â€žÃ˜Â§ Ã˜Â±Ã˜Â§ Ã˜Â¨Ã˜Â±Ã˜Â±Ã˜Â³Ã›Å’ ÃšÂ©Ã™â€ Ã›Å’Ã˜Â¯.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        TempData["Notice"] = $"ÃšÂ©Ã˜Â§Ã™â€žÃ˜Â§Ã›Å’ Ã‚Â«{item.Name}Ã‚Â» Ã˜Â¨Ã˜Â§ ÃšÂ©Ã˜Â¯ {item.Sku} Ã˜Â«Ã˜Â¨Ã˜Âª Ã˜Â´Ã˜Â¯.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateLocationAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsCatalogManager(role))
            return Forbid();

        LocationCode = (LocationCode ?? "").Trim().ToUpperInvariant();
        LocationName = (LocationName ?? "").Trim();
        LocationDescription = string.IsNullOrWhiteSpace(LocationDescription) ? null : LocationDescription.Trim();

        if (LocationCode.Length is < 2 or > 32 || LocationName.Length is < 2 or > 120 ||
            (LocationDescription is { Length: > 500 }))
        {
            ModelState.AddModelError(string.Empty, "ÃšÂ©Ã˜Â¯Ã˜Å’ Ã™â€ Ã˜Â§Ã™â€¦ Ã›Å’Ã˜Â§ Ã˜ÂªÃ™Ë†Ã˜Â¶Ã›Å’Ã˜Â­ Ã™â€¦Ã˜Â­Ã™â€ž Ã˜Â§Ã™â€ Ã˜Â¨Ã˜Â§Ã˜Â± Ã™â€¦Ã˜Â¹Ã˜ÂªÃ˜Â¨Ã˜Â± Ã™â€ Ã›Å’Ã˜Â³Ã˜Âª.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        if (await db.WarehouseLocations.AnyAsync(x => x.Code == LocationCode))
        {
            ModelState.AddModelError(nameof(LocationCode), "Ã˜Â§Ã›Å’Ã™â€  ÃšÂ©Ã˜Â¯ Ã™â€¦Ã˜Â­Ã™â€ž Ã˜Â§Ã™â€ Ã˜Â¨Ã˜Â§Ã˜Â± Ã™â€šÃ˜Â¨Ã™â€žÃ˜Â§Ã™â€¹ Ã˜Â«Ã˜Â¨Ã˜Âª Ã˜Â´Ã˜Â¯Ã™â€¡ Ã˜Â§Ã˜Â³Ã˜Âª.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        var location = new WarehouseLocation
        {
            Code = LocationCode,
            Name = LocationName,
            Description = LocationDescription,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.WarehouseLocations.Add(location);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.Entry(location).State = EntityState.Detached;
            ModelState.AddModelError(string.Empty, "Ã˜Â«Ã˜Â¨Ã˜Âª Ã™â€¦Ã˜Â­Ã™â€ž Ã˜Â§Ã™â€ Ã˜Â¨Ã˜Â§Ã˜Â± Ã˜Â§Ã™â€ Ã˜Â¬Ã˜Â§Ã™â€¦ Ã™â€ Ã˜Â´Ã˜Â¯Ã˜â€º ÃšÂ©Ã˜Â¯ Ã™â€¦Ã˜Â­Ã™â€ž Ã˜Â±Ã˜Â§ Ã˜Â¨Ã˜Â±Ã˜Â±Ã˜Â³Ã›Å’ ÃšÂ©Ã™â€ Ã›Å’Ã˜Â¯.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        TempData["Notice"] = $"Ã™â€¦Ã˜Â­Ã™â€ž Ã˜Â§Ã™â€ Ã˜Â¨Ã˜Â§Ã˜Â± Ã‚Â«{location.Name}Ã‚Â» Ã˜Â«Ã˜Â¨Ã˜Âª Ã˜Â´Ã˜Â¯.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRecordMovementAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsMovementOperator(role)) return Forbid();
        if (db.CurrentCompanyId is not > 0 || MovementItemId <= 0 || MovementLocationId <= 0 ||
            MovementQuantity <= 0m || MovementQuantity != decimal.Round(MovementQuantity, 6) ||
            !Enum.IsDefined(MovementType) || MovementReference?.Trim().Length > 80 || MovementNotes?.Trim().Length > 1000)
        {
            ModelState.AddModelError(string.Empty, "ÃƒËœÃ‚Â§ÃƒËœÃ‚Â·Ãƒâ„¢Ã¢â‚¬Å¾ÃƒËœÃ‚Â§ÃƒËœÃ‚Â¹ÃƒËœÃ‚Â§ÃƒËœÃ‚Âª ÃƒÅ¡Ã‚Â¯ÃƒËœÃ‚Â±ÃƒËœÃ‚Â¯ÃƒËœÃ‚Â´ ÃƒËœÃ‚Â§Ãƒâ„¢Ã¢â‚¬Â ÃƒËœÃ‚Â¨ÃƒËœÃ‚Â§ÃƒËœÃ‚Â± Ãƒâ„¢Ã¢â‚¬Â¦ÃƒËœÃ‚Â¹ÃƒËœÃ‚ÂªÃƒËœÃ‚Â¨ÃƒËœÃ‚Â± Ãƒâ„¢Ã¢â‚¬Â Ãƒâ€ºÃ…â€™ÃƒËœÃ‚Â³ÃƒËœÃ‚Âª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }
        var item = await db.InventoryItems.AsNoTracking().AnyAsync(x => x.Id == MovementItemId && x.IsActive);
        var location = await db.WarehouseLocations.AsNoTracking().AnyAsync(x => x.Id == MovementLocationId && x.IsActive);
        if (!item || !location)
        {
            ModelState.AddModelError(string.Empty, "ÃƒÅ¡Ã‚Â©ÃƒËœÃ‚Â§Ãƒâ„¢Ã¢â‚¬Å¾ÃƒËœÃ‚Â§ Ãƒâ€ºÃ…â€™ÃƒËœÃ‚Â§ Ãƒâ„¢Ã¢â‚¬Â¦ÃƒËœÃ‚Â­Ãƒâ„¢Ã¢â‚¬Å¾ ÃƒËœÃ‚Â§Ãƒâ„¢Ã¢â‚¬Â ÃƒËœÃ‚Â¨ÃƒËœÃ‚Â§ÃƒËœÃ‚Â± Ãƒâ„¢Ã‚ÂÃƒËœÃ‚Â¹ÃƒËœÃ‚Â§Ãƒâ„¢Ã¢â‚¬Å¾ Ãƒâ„¢Ã‹â€  Ãƒâ„¢Ã¢â‚¬Â¦ÃƒËœÃ‚Â¹ÃƒËœÃ‚ÂªÃƒËœÃ‚Â¨ÃƒËœÃ‚Â± Ãƒâ„¢Ã¢â‚¬Â Ãƒâ€ºÃ…â€™ÃƒËœÃ‚Â³ÃƒËœÃ‚Âª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }
        await using var movementTx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var normalizedReference = string.IsNullOrWhiteSpace(MovementReference) ? null : MovementReference.Trim();
        if (normalizedReference is not null && await db.InventoryMovements.AnyAsync(x => x.ReferenceNumber == normalizedReference))
        {
            await movementTx.RollbackAsync();
            ModelState.AddModelError(nameof(MovementReference), "\u0634\u0645\u0627\u0631\u0647 \u0645\u0631\u062c\u0639 \u062a\u06a9\u0631\u0627\u0631\u06cc \u0627\u0633\u062a.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }
        if ((MovementType == InventoryMovementType.Issue || MovementType == InventoryMovementType.AdjustmentDecrease) &&
            await GetBalanceAsync(MovementItemId, MovementLocationId) < MovementQuantity)
        {
            ModelState.AddModelError(string.Empty, "Ãƒâ„¢Ã¢â‚¬Â¦Ãƒâ„¢Ã‹â€ ÃƒËœÃ‚Â¬Ãƒâ„¢Ã‹â€ ÃƒËœÃ‚Â¯Ãƒâ€ºÃ…â€™ Ãƒâ„¢Ã¢â‚¬Å¡ÃƒËœÃ‚Â§ÃƒËœÃ‚Â¨Ãƒâ„¢Ã¢â‚¬Å¾ÃƒÂ¢Ã¢â€šÂ¬Ã…â€™Ãƒâ„¢Ã¢â‚¬Â¦ÃƒËœÃ‚ÂµÃƒËœÃ‚Â±Ãƒâ„¢Ã‚Â ÃƒËœÃ‚Â¨ÃƒËœÃ‚Â±ÃƒËœÃ‚Â§Ãƒâ€ºÃ…â€™ ÃƒËœÃ‚Â®ÃƒËœÃ‚Â±Ãƒâ„¢Ã‹â€ ÃƒËœÃ‚Â¬ ÃƒÅ¡Ã‚Â©ÃƒËœÃ‚Â§Ãƒâ„¢Ã‚ÂÃƒâ€ºÃ…â€™ Ãƒâ„¢Ã¢â‚¬Â Ãƒâ€ºÃ…â€™ÃƒËœÃ‚Â³ÃƒËœÃ‚Âª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }
        db.InventoryMovements.Add(new InventoryMovement { CompanyId = db.CurrentCompanyId.Value,
            InventoryItemId = MovementItemId, WarehouseLocationId = MovementLocationId,
            Type = MovementType, Quantity = MovementQuantity,
            ReferenceNumber = normalizedReference,
            Notes = string.IsNullOrWhiteSpace(MovementNotes) ? null : MovementNotes.Trim(),
            CreatedByUserId = UserId, OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await movementTx.CommitAsync();
        TempData["Notice"] = "ÃƒÅ¡Ã‚Â¯ÃƒËœÃ‚Â±ÃƒËœÃ‚Â¯ÃƒËœÃ‚Â´ ÃƒËœÃ‚Â§Ãƒâ„¢Ã¢â‚¬Â ÃƒËœÃ‚Â¨ÃƒËœÃ‚Â§ÃƒËœÃ‚Â± ÃƒËœÃ‚Â«ÃƒËœÃ‚Â¨ÃƒËœÃ‚Âª ÃƒËœÃ‚Â´ÃƒËœÃ‚Â¯.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostTransferAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsMovementOperator(role)) return Forbid();
        if (db.CurrentCompanyId is not > 0 || TransferItemId <= 0 || SourceLocationId <= 0 ||
            DestinationLocationId <= 0 || SourceLocationId == DestinationLocationId ||
            TransferQuantity <= 0m || TransferQuantity != decimal.Round(TransferQuantity, 6) ||
            MovementNotes?.Trim().Length > 1000)
        {
            ModelState.AddModelError(string.Empty, "Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø§Ù†ØªÙ‚Ø§Ù„ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        if (!await db.InventoryItems.AnyAsync(x => x.Id == TransferItemId && x.IsActive) ||
            await db.WarehouseLocations.CountAsync(x => x.IsActive && (x.Id == SourceLocationId || x.Id == DestinationLocationId)) != 2)
        {
            ModelState.AddModelError(string.Empty, "Ú©Ø§Ù„Ø§ ÛŒØ§ Ù…Ø­Ù„ Ù…Ø¨Ø¯Ø£/Ù…Ù‚ØµØ¯ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var companyId = db.CurrentCompanyId.Value;
        var sourceLayers = await db.InventoryValuationLayers
            .Where(x => x.CompanyId == companyId && x.InventoryItemId == TransferItemId &&
                        x.WarehouseLocationId == SourceLocationId && x.RemainingQuantity > 0m)
            .OrderBy(x => x.EffectiveAtUtc).ThenBy(x => x.Id)
            .ToListAsync();
        var destinationHasValuation = await db.InventoryValuationLayers.AnyAsync(x =>
            x.CompanyId == companyId && x.InventoryItemId == TransferItemId &&
            x.WarehouseLocationId == DestinationLocationId && x.RemainingQuantity > 0m);

        if (sourceLayers.Count == 0 && destinationHasValuation)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Ø§Ù†ØªÙ‚Ø§Ù„ Ú©Ø§Ù„Ø§ÛŒ ÙØ§Ù‚Ø¯ Ù„Ø§ÛŒÙ‡ Ø¨Ù‡Ø§ Ø¨Ù‡ Ù…Ø­Ù„ÛŒ Ú©Ù‡ Ø¨Ø±Ø§ÛŒ Ù‡Ù…Ø§Ù† Ú©Ø§Ù„Ø§ Ù„Ø§ÛŒÙ‡ Ø¨Ù‡Ø§ Ø¯Ø§Ø±Ø¯ØŒ ØªØ§ Ø²Ù…Ø§Ù† ØªØ·Ø¨ÛŒÙ‚ Ø¨Ù‡Ø§ÛŒ Ù…ÙˆØ¬ÙˆØ¯ÛŒ Ù…Ø¬Ø§Ø² Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        if (await GetBalanceAsync(TransferItemId, SourceLocationId) < TransferQuantity)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Ù…ÙˆØ¬ÙˆØ¯ÛŒ Ø¢Ø²Ø§Ø¯ Ù…Ø­Ù„ Ù…Ø¨Ø¯Ø£ Ø¨Ø±Ø§ÛŒ Ø§ÛŒÙ† Ø§Ù†ØªÙ‚Ø§Ù„ Ú©Ø§ÙÛŒ Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        var reference = "TR-" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var occurredAt = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(MovementNotes) ? "Warehouse transfer" : MovementNotes.Trim();

        if (sourceLayers.Count == 0)
        {
            db.InventoryMovements.AddRange(
                new InventoryMovement { CompanyId = companyId, InventoryItemId = TransferItemId, WarehouseLocationId = SourceLocationId, Type = InventoryMovementType.Issue, Quantity = TransferQuantity, ReferenceNumber = reference, Notes = note, CreatedByUserId = UserId, OccurredAtUtc = occurredAt },
                new InventoryMovement { CompanyId = companyId, InventoryItemId = TransferItemId, WarehouseLocationId = DestinationLocationId, Type = InventoryMovementType.Receipt, Quantity = TransferQuantity, ReferenceNumber = reference, Notes = note, CreatedByUserId = UserId, OccurredAtUtc = occurredAt });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Notice"] = "Ø§Ù†ØªÙ‚Ø§Ù„ Ù…ÙˆØ¬ÙˆØ¯ÛŒ Ø«Ø¨Øª Ø´Ø¯.";
            return RedirectToPage();
        }

        if (await db.InventoryReservations.AnyAsync(x => x.CompanyId == companyId &&
            x.InventoryItemId == TransferItemId && x.WarehouseLocationId == SourceLocationId &&
            x.Status == InventoryReservationStatus.Active))
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Ø¨Ù‡â€ŒØ¯Ù„ÛŒÙ„ ÙˆØ¬ÙˆØ¯ Ø±Ø²Ø±Ùˆ ÙØ¹Ø§Ù„ Ø¹Ù…ÙˆÙ…ÛŒ Ø¨Ø±Ø§ÛŒ Ø§ÛŒÙ† Ú©Ø§Ù„Ø§ Ø¯Ø± Ù…Ø­Ù„ Ù…Ø¨Ø¯Ø£ØŒ Ø§Ù†ØªÙ‚Ø§Ù„ ØªØ§ ØªØ¹ÛŒÛŒÙ† Ø¨Ú† Ø±Ø²Ø±Ùˆ Ù…Ø¬Ø§Ø² Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        var candidateLotIds = sourceLayers.Select(x => x.InventoryLotId).Distinct().ToArray();
        if (await db.ProductionMaterialReservations.AnyAsync(x => x.CompanyId == companyId &&
            x.ComponentItemId == TransferItemId && x.WarehouseLocationId == SourceLocationId &&
            candidateLotIds.Contains(x.InventoryLotId) && x.Status == ProductionMaterialReservationStatus.Active))
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Ø­Ø¯Ø§Ù‚Ù„ ÛŒÚ©ÛŒ Ø§Ø² Ø¨Ú†â€ŒÙ‡Ø§ÛŒ Ø¯Ø§Ø±Ø§ÛŒ Ø¨Ù‡Ø§ÛŒ Ù‚Ø§Ø¨Ù„ Ø§Ù†ØªÙ‚Ø§Ù„ØŒ Ø±Ø²Ø±Ùˆ ÙØ¹Ø§Ù„ ØªÙˆÙ„ÛŒØ¯ Ø¯Ø§Ø±Ø¯Ø› Ø§Ù†ØªÙ‚Ø§Ù„ Ø§ÛŒÙ† Ø¨Ú†â€ŒÙ‡Ø§ Ù…Ø¬Ø§Ø² Ù†ÛŒØ³Øª.");
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        var lotQuality = await db.InventoryLots
            .Where(x => candidateLotIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.QualityStatus);

        IReadOnlyList<InventoryValuationTransferSlice> plan;
        try
        {
            plan = InventoryValuationTransferPlanner.Plan(sourceLayers, lotQuality, TransferItemId, SourceLocationId, TransferQuantity);
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, ex.Message);
            SetPermissions(role); await LoadDataAsync(); return Page();
        }

        var created = new List<(InventoryMovement Source, InventoryMovement Destination, InventoryValuationLayer SourceLayer, InventoryValuationTransferSlice Slice)>();
        foreach (var slice in plan)
        {
            var sourceLayer = sourceLayers.Single(x => x.Id == slice.SourceLayerId);
            sourceLayer.RemainingQuantity -= slice.Quantity;
            var sourceMovement = new InventoryMovement
            {
                CompanyId = companyId, InventoryItemId = TransferItemId, InventoryLotId = slice.InventoryLotId,
                WarehouseLocationId = SourceLocationId, Type = InventoryMovementType.Issue,
                Quantity = slice.Quantity, ReferenceNumber = reference, Notes = note,
                CreatedByUserId = UserId, OccurredAtUtc = occurredAt
            };
            var destinationMovement = new InventoryMovement
            {
                CompanyId = companyId, InventoryItemId = TransferItemId, InventoryLotId = slice.InventoryLotId,
                WarehouseLocationId = DestinationLocationId, Type = InventoryMovementType.Receipt,
                Quantity = slice.Quantity, ReferenceNumber = reference, Notes = note,
                CreatedByUserId = UserId, OccurredAtUtc = occurredAt
            };
            db.InventoryMovements.AddRange(sourceMovement, destinationMovement);
            created.Add((sourceMovement, destinationMovement, sourceLayer, slice));
        }

        await db.SaveChangesAsync();

        var transferDestinations = new List<(InventoryMovement Source, InventoryMovement Destination, InventoryValuationLayer SourceLayer, InventoryValuationLayer DestinationLayer, InventoryValuationTransferSlice Slice)>();
        foreach (var entry in created)
        {
            var slice = entry.Slice;
            var extendedCost = decimal.Round(slice.Quantity * slice.UnitCost, 2, MidpointRounding.AwayFromZero);
            var destinationLayer = new InventoryValuationLayer
            {
                CompanyId = companyId, InventoryItemId = TransferItemId,
                InventoryLotId = slice.InventoryLotId, WarehouseLocationId = DestinationLocationId,
                SourceMovementId = entry.Destination.Id, OriginalQuantity = slice.Quantity,
                RemainingQuantity = slice.Quantity, UnitCost = slice.UnitCost,
                CurrencyCode = slice.CurrencyCode, ValuationMethod = slice.ValuationMethod,
                EffectiveAtUtc = occurredAt, CreatedByUserId = UserId, CreatedAtUtc = occurredAt
            };
            db.InventoryValuationLayers.Add(destinationLayer);
            transferDestinations.Add((entry.Source, entry.Destination, entry.SourceLayer, destinationLayer, slice));
            db.InventoryValuationAllocations.Add(new InventoryValuationAllocation
            {
                CompanyId = companyId, InventoryValuationLayerId = entry.SourceLayer.Id,
                InventoryMovementId = entry.Source.Id, Quantity = slice.Quantity,
                UnitCostSnapshot = slice.UnitCost, ExtendedCost = extendedCost,
                CurrencyCode = slice.CurrencyCode, ValuationMethod = slice.ValuationMethod,
                AllocatedAtUtc = occurredAt, CreatedByUserId = UserId
            });
        }

        await db.SaveChangesAsync();
        foreach (var entry in transferDestinations)
        {
            var extendedCost = decimal.Round(entry.Slice.Quantity * entry.Slice.UnitCost, 2, MidpointRounding.AwayFromZero);
            db.InventoryValuationTransferLines.Add(new InventoryValuationTransferLine
            {
                CompanyId = companyId, TransferReference = reference,
                SourceMovementId = entry.Source.Id, DestinationMovementId = entry.Destination.Id,
                SourceValuationLayerId = entry.SourceLayer.Id, DestinationValuationLayerId = entry.DestinationLayer.Id,
                Quantity = entry.Slice.Quantity, UnitCostSnapshot = entry.Slice.UnitCost,
                ExtendedCost = extendedCost, CurrencyCode = entry.Slice.CurrencyCode,
                CreatedAtUtc = occurredAt, CreatedByUserId = UserId
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = "Ø§Ù†ØªÙ‚Ø§Ù„ Ø¨Ú†â€ŒÙ…Ø­ÙˆØ± Ù‡Ù…Ø±Ø§Ù‡ Ø¨Ø§ Ø­ÙØ¸ Ù„Ø§ÛŒÙ‡â€ŒÙ‡Ø§ÛŒ Ø¨Ù‡Ø§ÛŒ ØªÙ…Ø§Ù…â€ŒØ´Ø¯Ù‡ Ø«Ø¨Øª Ø´Ø¯.";
        return RedirectToPage();
    }
    private async Task<decimal> GetBalanceAsync(int itemId, int locationId)
    {
        var inbound = await db.InventoryMovements
            .Where(x => x.InventoryItemId == itemId && x.WarehouseLocationId == locationId &&
                (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var outbound = await db.InventoryMovements
            .Where(x => x.InventoryItemId == itemId && x.WarehouseLocationId == locationId &&
                (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease))
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var reserved = await db.InventoryReservations.Where(x => x.InventoryItemId == itemId && x.WarehouseLocationId == locationId && x.Status == InventoryReservationStatus.Active).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        return inbound - outbound - reserved;
    }

    private void SetPermissions(string? role)
    {
        CanManageCatalog = IsCatalogManager(role);
        CanRecordMovement = IsMovementOperator(role);
    }

    private async Task LoadDataAsync()
    {
        Items = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Take(500).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Take(250).ToListAsync();

        var aggregates = await db.InventoryMovements.AsNoTracking()
            .GroupBy(x => new { x.InventoryItemId, x.WarehouseLocationId })
            .Select(g => new
            {
                g.Key.InventoryItemId,
                g.Key.WarehouseLocationId,
                Inbound = g.Where(x => x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease)
                    .Sum(x => (decimal?)x.Quantity) ?? 0m,
                Outbound = g.Where(x => x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease)
                    .Sum(x => (decimal?)x.Quantity) ?? 0m
            })
            .ToListAsync();

        var itemById = Items.ToDictionary(x => x.Id);
        var locationById = Locations.ToDictionary(x => x.Id);
        var locationRows = aggregates
            .Where(x => itemById.ContainsKey(x.InventoryItemId) && locationById.ContainsKey(x.WarehouseLocationId))
            .Select(x =>
            {
                var item = itemById[x.InventoryItemId];
                return new LocationStockRow(item.Sku, item.Name, locationById[x.WarehouseLocationId].Name,
                    item.Unit, x.Inbound - x.Outbound);
            })
            .OrderBy(x => x.ItemName).ThenBy(x => x.LocationName)
            .ToList();
        LocationBalances = locationRows;

        var totals = aggregates.GroupBy(x => x.InventoryItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Inbound - x.Outbound));
        ItemStocks = Items.Select(item =>
        {
            var onHand = totals.GetValueOrDefault(item.Id, 0m);
            return new ItemStockRow(item.Id, item.Sku, item.Name, item.Unit, onHand,
                item.ReorderPoint, item.ReorderPoint > 0m && onHand <= item.ReorderPoint);
        }).OrderBy(x => x.Name).ToList();

        RecentMovements = await (
            from movement in db.InventoryMovements.AsNoTracking()
            join item in db.InventoryItems.AsNoTracking()
                on new { movement.CompanyId, Id = movement.InventoryItemId } equals new { item.CompanyId, item.Id }
            join location in db.WarehouseLocations.AsNoTracking()
                on new { movement.CompanyId, Id = movement.WarehouseLocationId } equals new { location.CompanyId, location.Id }
            orderby movement.OccurredAtUtc descending
            select new MovementRow(movement.ReferenceNumber, item.Sku, item.Name, location.Name,
                movement.Type, movement.Quantity, movement.OccurredAtUtc))
            .Take(100)
            .ToListAsync();
    }
}
