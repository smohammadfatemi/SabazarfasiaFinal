using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class RolePermissionsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService permissionService) : PageModel
{
    private static readonly string[] StandardRoles =
        ["Employee", "Technician", "WarehouseStaff", "WarehouseManager"];

    public IReadOnlyList<PortalMenuDefinition> Menus { get; } =
        PortalMenuCatalog.All.Where(x => x.Key != "RolePermissions").ToArray();

    public IReadOnlyList<(string Key, string Title)> Roles { get; private set; } = [];
    public string? Message { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string SelectedRole { get; set; } = "Employee";

    [BindProperty]
    public List<string> AllowedMenuKeys { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await permissionService.CanManageRolePermissionsAsync(User, cancellationToken))
            return Forbid();

        await LoadRolesAsync(cancellationToken);
        if (!Roles.Any(x => x.Key == SelectedRole))
            SelectedRole = Roles.FirstOrDefault().Key ?? "Employee";

        var companyId = companyScope.CompanyId;
        if (companyId is null) return Forbid();
        var rows = await db.CompanyMenuPermissions.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Role == SelectedRole)
            .ToListAsync(cancellationToken);

        // Before the first save, keep the current portal behaviour unchanged.
        AllowedMenuKeys = Menus
            .Where(menu => !rows.Any(row => row.MenuKey == menu.Key) || rows.Single(row => row.MenuKey == menu.Key).IsAllowed)
            .Select(menu => menu.Key)
            .ToList();
        Message = TempData["RolePermissionsNotice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!await permissionService.CanManageRolePermissionsAsync(User, cancellationToken))
            return Forbid();

        await LoadRolesAsync(cancellationToken);
        if (!Roles.Any(x => x.Key == SelectedRole))
            return Forbid();

        var validKeys = Menus.Select(x => x.Key).ToHashSet(StringComparer.Ordinal);
        if (AllowedMenuKeys.Any(x => !validKeys.Contains(x)))
            return BadRequest();

        var companyId = companyScope.CompanyId;
        if (companyId is null) return Forbid();

        var rows = await db.CompanyMenuPermissions
            .Where(x => x.CompanyId == companyId && x.Role == SelectedRole)
            .ToListAsync(cancellationToken);
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        var allowed = AllowedMenuKeys.ToHashSet(StringComparer.Ordinal);
        foreach (var menu in Menus)
        {
            var row = rows.SingleOrDefault(x => x.MenuKey == menu.Key);
            if (row is null)
            {
                row = new CompanyMenuPermission
                {
                    CompanyId = companyId.Value,
                    Role = SelectedRole,
                    MenuKey = menu.Key
                };
                db.CompanyMenuPermissions.Add(row);
            }

            row.IsAllowed = allowed.Contains(menu.Key);
            row.UpdatedByUserId = actorId;
            row.UpdatedAtUtc = DateTime.UtcNow;
        }

        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId.Value,
            UserId = actorId,
            ActionKey = "security.role_menu_permissions_updated",
            Description = "Ø¯Ø³ØªØ±Ø³ÛŒ Ù…Ù†ÙˆÙ‡Ø§ÛŒ Ù†Ù‚Ø´ " + SelectedRole + " Ø¨Ù‡â€ŒØ±ÙˆØ²Ø±Ø³Ø§Ù†ÛŒ Ø´Ø¯.",
            EntityType = "CompanyMenuPermission",
            EntityId = SelectedRole,
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        TempData["RolePermissionsNotice"] = "Ø¯Ø³ØªØ±Ø³ÛŒâ€ŒÙ‡Ø§ÛŒ Ù†Ù‚Ø´ Ø¨Ø§ Ù…ÙˆÙÙ‚ÛŒØª Ø°Ø®ÛŒØ±Ù‡ Ø´Ø¯.";
        return RedirectToPage(new { selectedRole = SelectedRole });
    }

    private async Task LoadRolesAsync(CancellationToken cancellationToken)
    {
        var isSuperAdmin = (await permissionService.GetCurrentRoleAsync(User, cancellationToken)) == "SuperAdmin";
        Roles = isSuperAdmin
            ? StandardRoles.Append("CompanyAdmin").Select(x => (x, RoleTitle(x))).ToArray()
            : StandardRoles.Select(x => (x, RoleTitle(x))).ToArray();
    }

    private static string RoleTitle(string role) => role switch
    {
        "Employee" => "Ú©Ø§Ø±Ù…Ù†Ø¯",
        "Technician" => "Ú©Ø§Ø±Ø´Ù†Ø§Ø³ ÙÙ†Ø§ÙˆØ±ÛŒ Ø§Ø·Ù„Ø§Ø¹Ø§Øª",
        "WarehouseStaff" => "Ø§Ù†Ø¨Ø§Ø±Ø¯Ø§Ø±",
        "WarehouseManager" => "Ù…Ø¯ÛŒØ± Ø§Ù†Ø¨Ø§Ø±",
        "CompanyAdmin" => "Ù…Ø¯ÛŒØ± Ø´Ø±Ú©Øª",
        _ => role
    };
}