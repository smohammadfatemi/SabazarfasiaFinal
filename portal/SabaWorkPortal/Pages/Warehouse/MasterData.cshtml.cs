using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public sealed class MasterDataModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<InventoryCategory> Categories { get; private set; } = [];
    public IReadOnlyList<InventoryUnit> Units { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<InventoryBin> Bins { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public string CategoryCode { get; set; } = "";
    [BindProperty] public string CategoryName { get; set; } = "";
    [BindProperty] public int? ParentCategoryId { get; set; }
    [BindProperty] public string UnitCode { get; set; } = "";
    [BindProperty] public string UnitName { get; set; } = "";
    [BindProperty] public string? UnitSymbol { get; set; }
    [BindProperty] public int FromUnitId { get; set; }
    [BindProperty] public int ToUnitId { get; set; }
    [BindProperty] public decimal ConversionFactor { get; set; }
    [BindProperty] public int BinLocationId { get; set; }
    [BindProperty] public string BinCode { get; set; } = "";
    [BindProperty] public string BinName { get; set; } = "";
    [BindProperty] public string BinLevelType { get; set; } = "Shelf";
    [BindProperty] public int? ParentBinId { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private async Task<bool> IsManagerAsync()
    {
        if (db.CurrentCompanyId is not > 0 || UserId.Length == 0) return false;
        return User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AnyAsync(x =>
            x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive &&
            (x.Role == "CompanyAdmin" || x.Role == "WarehouseManager"));
    }
    public async Task<IActionResult> OnGetAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        await LoadAsync(); Notice = TempData["Notice"] as string; return Page();
    }
    public async Task<IActionResult> OnPostCategoryAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        CategoryCode = CategoryCode.Trim().ToUpperInvariant(); CategoryName = CategoryName.Trim();
        if (CategoryCode.Length is < 2 or > 32 || CategoryName.Length is < 2 or > 160 ||
            await db.InventoryCategories.AnyAsync(x => x.Code == CategoryCode))
            return await InvalidAsync("کد و نام گروه کالا معتبر و کد باید یکتا باشد.");
        if (ParentCategoryId.HasValue && !await db.InventoryCategories.AnyAsync(x => x.Id == ParentCategoryId))
            return await InvalidAsync("گروه والد معتبر نیست.");
        db.InventoryCategories.Add(new InventoryCategory { Code = CategoryCode, Name = CategoryName, ParentId = ParentCategoryId });
        await db.SaveChangesAsync(); TempData["Notice"] = "گروه کالا ثبت شد."; return RedirectToPage();
    }
    public async Task<IActionResult> OnPostUnitAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        UnitCode = UnitCode.Trim().ToUpperInvariant(); UnitName = UnitName.Trim(); UnitSymbol = UnitSymbol?.Trim();
        if (UnitCode.Length is < 1 or > 24 || UnitName.Length is < 2 or > 80 ||
            await db.InventoryUnits.AnyAsync(x => x.Code == UnitCode))
            return await InvalidAsync("کد و نام واحد معتبر و کد باید یکتا باشد.");
        db.InventoryUnits.Add(new InventoryUnit { Code = UnitCode, Name = UnitName, Symbol = UnitSymbol });
        await db.SaveChangesAsync(); TempData["Notice"] = "واحد سنجش ثبت شد."; return RedirectToPage();
    }
    public async Task<IActionResult> OnPostConversionAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        if (FromUnitId == ToUnitId || ConversionFactor <= 0 || ConversionFactor > 1000000000m ||
            !await db.InventoryUnits.AnyAsync(x => x.Id == FromUnitId && x.IsActive) ||
            !await db.InventoryUnits.AnyAsync(x => x.Id == ToUnitId && x.IsActive))
            return await InvalidAsync("واحد مبدأ، مقصد یا ضریب تبدیل معتبر نیست.");
        db.InventoryUnitConversions.Add(new InventoryUnitConversion { FromUnitId = FromUnitId, ToUnitId = ToUnitId, Factor = ConversionFactor });
        await db.SaveChangesAsync(); TempData["Notice"] = "تبدیل واحد ثبت شد."; return RedirectToPage();
    }
    public async Task<IActionResult> OnPostBinAsync()
    {
        if (!await IsManagerAsync()) return Forbid();
        BinCode = BinCode.Trim().ToUpperInvariant(); BinName = BinName.Trim();
        if (BinCode.Length is < 1 or > 32 || BinName.Length is < 2 or > 100 ||
            !await db.WarehouseLocations.AnyAsync(x => x.Id == BinLocationId && x.IsActive) ||
            await db.InventoryBins.AnyAsync(x => x.WarehouseLocationId == BinLocationId && x.Code == BinCode))
            return await InvalidAsync("کد، نام یا انبار محل نگهداری معتبر نیست.");
        db.InventoryBins.Add(new InventoryBin { WarehouseLocationId = BinLocationId, Code = BinCode, Name = BinName, LevelType = BinLevelType, ParentBinId = ParentBinId });
        await db.SaveChangesAsync(); TempData["Notice"] = "محل نگهداری ثبت شد."; return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message)
    { ModelState.AddModelError(string.Empty, message); await LoadAsync(); return Page(); }
    private async Task LoadAsync()
    {
        Categories = await db.InventoryCategories.AsNoTracking().OrderBy(x => x.Code).Take(500).ToListAsync();
        Units = await db.InventoryUnits.AsNoTracking().OrderBy(x => x.Code).Take(200).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code).Take(250).ToListAsync();
        Bins = await db.InventoryBins.AsNoTracking().OrderBy(x => x.Code).Take(500).ToListAsync();
    }
}