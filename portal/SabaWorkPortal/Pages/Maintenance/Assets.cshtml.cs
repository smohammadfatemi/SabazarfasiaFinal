using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class AssetsModel(PortalDbContext db) : PageModel
{
    public sealed record AssetOption(int Id, string Code, string Name, bool Active);
    public IReadOnlyList<AssetOption> Assets { get; private set; } = [];
    public IReadOnlyList<AssetOption> ParentAssets { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public int? AssetId { get; set; }
    [BindProperty] public string AssetCode { get; set; } = "";
    [BindProperty] public string AssetName { get; set; } = "";
    [BindProperty] public int? ParentAssetId { get; set; }
    [BindProperty] public string? Manufacturer { get; set; }
    [BindProperty] public string? Model { get; set; }
    [BindProperty] public string? SerialNumber { get; set; }
    [BindProperty] public string? Location { get; set; }
    [BindProperty] public decimal? RatedCapacity { get; set; }
    [BindProperty] public string? CapacityUnit { get; set; }
    [BindProperty] public DateTime? InstalledDate { get; set; }
    [BindProperty] public string? ManualReference { get; set; }
    [BindProperty] public string? WarrantyReference { get; set; }
    [BindProperty] public DateTime? WarrantyEndsDate { get; set; }
    [BindProperty] public MaintenanceAssetCriticality Criticality { get; set; } = MaintenanceAssetCriticality.Medium;
    [BindProperty] public MaintenanceAssetOperationalStatus OperationalStatus { get; set; } = MaintenanceAssetOperationalStatus.InService;
    [BindProperty] public string? TechnicalNotes { get; set; }
    [BindProperty] public MaintenanceStrategy Strategy { get; set; } = MaintenanceStrategy.Preventive;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() =>
        CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();

    private async Task<bool> CanManageAsync()
    {
        var role = await RoleAsync();
        return User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager";
    }

    public async Task<IActionResult> OnGetAsync(int? editId)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "QualityManager"))
            return Forbid();

        Notice = TempData["MaintenanceAssetsNotice"] as string;
        await LoadAsync();
        if (editId.HasValue)
        {
            var existing = await db.MaintenanceAssets.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == editId.Value && x.IsActive);
            if (existing is null) return NotFound();
            AssetId = existing.Id; AssetCode = existing.AssetCode; AssetName = existing.Name; ParentAssetId = existing.ParentAssetId;
            Manufacturer = existing.Manufacturer; Model = existing.Model; SerialNumber = existing.SerialNumber; Location = existing.Location;
            RatedCapacity = existing.RatedCapacity; CapacityUnit = existing.CapacityUnit; InstalledDate = existing.InstalledAtUtc;
            ManualReference = existing.ManualReference; WarrantyReference = existing.WarrantyReference; WarrantyEndsDate = existing.WarrantyEndsAtUtc;
            Criticality = existing.Criticality; Strategy = existing.Strategy; OperationalStatus = existing.OperationalStatus; TechnicalNotes = existing.TechnicalNotes;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();

        AssetCode = (AssetCode ?? "").Trim().ToUpperInvariant();
        AssetName = (AssetName ?? "").Trim();
        if (CompanyId <= 0 || AssetCode.Length is < 2 or > 40 || AssetName.Length is < 2 or > 160 ||
            (RatedCapacity.HasValue && RatedCapacity.Value <= 0) ||
            !Enum.IsDefined(Criticality) || !Enum.IsDefined(Strategy) || !Enum.IsDefined(OperationalStatus))
            return await InvalidAsync("Invalid asset data.");

        if (ParentAssetId.HasValue && (ParentAssetId.Value == AssetId ||
            !await db.MaintenanceAssets.AnyAsync(x => x.CompanyId == CompanyId && x.Id == ParentAssetId.Value && x.IsActive)))
            return await InvalidAsync("Parent asset is not available in the active company.");

        if (AssetId.HasValue && ParentAssetId.HasValue)
        {
            var visited = new HashSet<int>();
            int? ancestorId = ParentAssetId;
            while (ancestorId.HasValue)
            {
                if (ancestorId.Value == AssetId.Value) return await InvalidAsync("The selected parent would create a circular asset hierarchy.");
                if (!visited.Add(ancestorId.Value)) return await InvalidAsync("The existing parent hierarchy contains a cycle and must be corrected first.");
                ancestorId = await db.MaintenanceAssets.Where(x => x.CompanyId == CompanyId && x.Id == ancestorId.Value)
                    .Select(x => x.ParentAssetId).SingleOrDefaultAsync();
            }
        }

        if (await db.MaintenanceAssets.AnyAsync(x => x.CompanyId == CompanyId && x.AssetCode == AssetCode && (!AssetId.HasValue || x.Id != AssetId.Value)))
            return await InvalidAsync("Asset code already exists.");

        MaintenanceAsset asset;
        if (AssetId.HasValue)
        {
            var existing = await db.MaintenanceAssets.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == AssetId.Value && x.IsActive);
            if (existing is null) return NotFound();
            asset = existing;
        }
        else
        {
            asset = new MaintenanceAsset { CreatedByUserId = UserId };
            db.MaintenanceAssets.Add(asset);
        }

        asset.AssetCode = AssetCode;
        asset.Name = AssetName;
        asset.ParentAssetId = ParentAssetId;
        asset.Manufacturer = Clean(Manufacturer, 100);
        asset.Model = Clean(Model, 100);
        asset.SerialNumber = Clean(SerialNumber, 120);
        asset.Location = Clean(Location, 160);
        asset.RatedCapacity = RatedCapacity;
        asset.CapacityUnit = Clean(CapacityUnit, 30);
        asset.InstalledAtUtc = InstalledDate.HasValue ? DateTime.SpecifyKind(InstalledDate.Value.Date, DateTimeKind.Utc) : null;
        asset.ManualReference = Clean(ManualReference, 500);
        asset.WarrantyReference = Clean(WarrantyReference, 500);
        asset.WarrantyEndsAtUtc = WarrantyEndsDate.HasValue ? DateTime.SpecifyKind(WarrantyEndsDate.Value.Date, DateTimeKind.Utc) : null;
        asset.Criticality = Criticality;
        asset.OperationalStatus = OperationalStatus;
        asset.Strategy = Strategy;
        asset.TechnicalNotes = Clean(TechnicalNotes, 2000);

        await db.SaveChangesAsync();
        TempData["MaintenanceAssetsNotice"] = AssetId.HasValue ? "Asset updated." : "Asset registered.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var asset = await db.MaintenanceAssets.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id && x.IsActive);
        if (asset is null) return NotFound();
        if (await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.AssetId == id &&
            (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
            return await InvalidAsync("An asset with an open or in-progress work order cannot be deactivated.");
        if (await db.MaintenanceAssets.AnyAsync(x => x.CompanyId == CompanyId && x.ParentAssetId == id && x.IsActive))
            return await InvalidAsync("Deactivate or reassign active child assets before deactivating this parent asset.");
        asset.IsActive = false;
        await db.SaveChangesAsync();
        TempData["MaintenanceAssetsNotice"] = "Asset deactivated; its maintenance history has been retained.";
        return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        Assets = await db.MaintenanceAssets.AsNoTracking()
            .OrderBy(x => x.AssetCode)
            .Select(x => new AssetOption(x.Id, x.AssetCode, x.Name, x.IsActive))
            .ToListAsync();

        ParentAssets = Assets.Where(x => x.Active).ToArray();
    }

    private static string? Clean(string? value, int max)
    {
        var cleaned = value?.Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned[..Math.Min(cleaned.Length, max)];
    }
}
