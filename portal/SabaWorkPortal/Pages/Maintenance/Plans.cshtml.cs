using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class PlansModel(PortalDbContext db) : PageModel
{
    public sealed record AssetOption(int Id, string Code, string Name);
    public sealed record PlanRow(int Id, int AssetId, string AssetCode, string AssetName, string Title,
        int IntervalDays, DateTime LastPerformedUtc, DateTime NextDueUtc, bool Active,
        string? RequiredSkill, string? RequiredTools, string? SafetyRequirements);

    public IReadOnlyList<AssetOption> Assets { get; private set; } = [];
    public IReadOnlyList<PlanRow> Plans { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public int AssetId { get; set; }
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public int IntervalDays { get; set; } = 30;
    [BindProperty] public DateTime LastPerformedDate { get; set; } = DateTime.Today;
    [BindProperty] public string Checklist { get; set; } = "";
    [BindProperty] public string? RequiredSkill { get; set; }
    [BindProperty] public string? RequiredTools { get; set; }
    [BindProperty] public string? SafetyRequirements { get; set; }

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
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))
            return Forbid();

        Notice = TempData["MaintenancePlansNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        Title = (Title ?? "").Trim();
        Checklist = (Checklist ?? "").Trim();

        if (CompanyId <= 0 || Title.Length is < 3 or > 160 || IntervalDays is < 1 or > 3650 ||
            LastPerformedDate == default || Checklist.Length is < 5 or > 3000)
            return await InvalidAsync("Invalid preventive maintenance plan data.");

        if (!await db.MaintenanceAssets.AnyAsync(x => x.Id == AssetId && x.IsActive))
            return await InvalidAsync("Selected asset is not active in the current company.");

        var last = DateTime.SpecifyKind(LastPerformedDate.Date, DateTimeKind.Utc);
        db.MaintenancePlans.Add(new MaintenancePlan
        {
            AssetId = AssetId,
            Title = Title,
            IntervalDays = IntervalDays,
            LastPerformedAtUtc = last,
            NextDueAtUtc = last.AddDays(IntervalDays),
            Checklist = Checklist,
            RequiredSkill = Clean(RequiredSkill, 500),
            RequiredTools = Clean(RequiredTools, 1000),
            SafetyRequirements = Clean(SafetyRequirements, 2000),
            CreatedByUserId = UserId
        });

        await db.SaveChangesAsync();
        TempData["MaintenancePlansNotice"] = "Preventive maintenance plan created.";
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
        Assets = await db.MaintenanceAssets.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.AssetCode)
            .Select(x => new AssetOption(x.Id, x.AssetCode, x.Name)).ToListAsync();

        Plans = await db.MaintenancePlans.AsNoTracking()
            .Join(db.MaintenanceAssets.AsNoTracking(),
                p => new { p.CompanyId, Id = p.AssetId },
                a => new { a.CompanyId, Id = a.Id },
                (p, a) => new PlanRow(p.Id, p.AssetId, a.AssetCode, a.Name, p.Title,
                    p.IntervalDays, p.LastPerformedAtUtc, p.NextDueAtUtc, p.IsActive,
                    p.RequiredSkill, p.RequiredTools, p.SafetyRequirements))
            .OrderBy(x => x.NextDueUtc).ToListAsync();
    }

    private static string? Clean(string? value, int max)
    {
        var cleaned = value?.Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned[..Math.Min(cleaned.Length, max)];
    }
}
