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
public sealed class IndexModel(PortalDbContext db) : PageModel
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
            ModelState.AddModelError(string.Empty, "کد، نام، واحد یا نقطه سفارش کالا معتبر نیست.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        if (await db.InventoryItems.AnyAsync(x => x.Sku == ItemSku))
        {
            ModelState.AddModelError(nameof(ItemSku), "این کد کالا قبلاً در شرکت فعال ثبت شده است.");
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
            ModelState.AddModelError(string.Empty, "ثبت کالا انجام نشد؛ کد کالا را بررسی کنید.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        TempData["Notice"] = $"کالای «{item.Name}» با کد {item.Sku} ثبت شد.";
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
            ModelState.AddModelError(string.Empty, "کد، نام یا توضیح محل انبار معتبر نیست.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        if (await db.WarehouseLocations.AnyAsync(x => x.Code == LocationCode))
        {
            ModelState.AddModelError(nameof(LocationCode), "این کد محل انبار قبلاً ثبت شده است.");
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
            ModelState.AddModelError(string.Empty, "ثبت محل انبار انجام نشد؛ کد محل را بررسی کنید.");
            SetPermissions(role);
            await LoadDataAsync();
            return Page();
        }

        TempData["Notice"] = $"محل انبار «{location.Name}» ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRecordMovementAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsMovementOperator(role)) return Forbid();
        ModelState.AddModelError(string.Empty, "برای حفظ ردیابی مواد، رسید و حواله باید از صفحه ردیابی بچ ثبت شوند.");
        SetPermissions(role);
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostTransferAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null || !IsMovementOperator(role)) return Forbid();
        ModelState.AddModelError(string.Empty, "انتقال مواد بچ‌دار تا تکمیل گردش انتقال بچ از این فرم غیرفعال است.");
        SetPermissions(role);
        await LoadDataAsync();
        return Page();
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
        return inbound - outbound;
    }

    private void SetPermissions(string? role)
    {
        CanManageCatalog = IsCatalogManager(role);
        CanRecordMovement = IsMovementOperator(role);
    }

    private async Task LoadDataAsync()
    {
        Items = await db.InventoryItems.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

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