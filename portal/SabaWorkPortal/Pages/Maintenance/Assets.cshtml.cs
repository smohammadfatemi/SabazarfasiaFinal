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

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "QualityManager"))
            return Forbid();

        Notice = TempData["MaintenanceAssetsNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();

        AssetCode = (AssetCode ?? "").Trim().ToUpperInvariant();
        AssetName = (AssetName ?? "").Trim();
        if (CompanyId <= 0 || AssetCode.Length is < 2 or > 40 || AssetName.Length is < 2 or > 160 ||
            (RatedCapacity.HasValue && RatedCapacity.Value <= 0) ||
            !Enum.IsDefined(Criticality) || !Enum.IsDefined(Strategy))
            return await InvalidAsync("Invalid asset data.");

        if (ParentAssetId.HasValue &&
            !await db.MaintenanceAssets.AnyAsync(x => x.Id == ParentAssetId.Value && x.IsActive))
            return await InvalidAsync("Parent asset is not available in the active company.");

        if (await db.MaintenanceAssets.AnyAsync(x => x.AssetCode == AssetCode))
            return await InvalidAsync("Asset code already exists.");

        db.MaintenanceAssets.Add(new MaintenanceAsset
        {
            AssetCode = AssetCode,
            Name = AssetName,
            ParentAssetId = ParentAssetId,
            Manufacturer = Clean(Manufacturer, 100),
            Model = Clean(Model, 100),
            SerialNumber = Clean(SerialNumber, 120),
            Location = Clean(Location, 160),
            RatedCapacity = RatedCapacity,
            CapacityUnit = Clean(CapacityUnit, 30),
            InstalledAtUtc = InstalledDate.HasValue ? DateTime.SpecifyKind(InstalledDate.Value.Date, DateTimeKind.Utc) : null,
            ManualReference = Clean(ManualReference, 500),
            WarrantyReference = Clean(WarrantyReference, 500),
            WarrantyEndsAtUtc = WarrantyEndsDate.HasValue ? DateTime.SpecifyKind(WarrantyEndsDate.Value.Date, DateTimeKind.Utc) : null,
            Criticality = Criticality,
            Strategy = Strategy,
            CreatedByUserId = UserId
        });

        await db.SaveChangesAsync();
        TempData["MaintenanceAssetsNotice"] = "Asset registered.";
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
