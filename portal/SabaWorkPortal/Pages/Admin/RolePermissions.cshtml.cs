using System.Data;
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
    public IReadOnlyList<PortalMenuDefinition> Menus => PortalMenuCatalog.All
        .Where(x => x.Key is not ("RolePermissions" or "Memberships" or "Branding")
            && (SelectedRole == "CompanyAdmin" || x.Key is not ("CrmAdmin" or "Integrations" or "PersonnelIntegration" or "QuotationTemplates")))
        .ToArray();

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

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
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
            Description = "سطح دسترسی نقش " + SelectedRole + " توسط مدیر سامانه به‌روزرسانی شد.",
            EntityType = "CompanyMenuPermission",
            EntityId = SelectedRole,
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["RolePermissionsNotice"] = "سطح دسترسی این نقش با موفقیت به‌روزرسانی شد.";
        return RedirectToPage(new { selectedRole = SelectedRole });
    }

    private async Task LoadRolesAsync(CancellationToken cancellationToken)
    {
        var isSuperAdmin = (await permissionService.GetCurrentRoleAsync(User, cancellationToken)) == "SuperAdmin";
        var companyId = companyScope.CompanyId;
        var assignedRoles = companyId is > 0
            ? await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == companyId.Value && x.Role != "SuperAdmin")
                .Select(x => x.Role)
                .Distinct()
                .ToListAsync(cancellationToken)
            : [];

        var roleKeys = PortalRoleCatalog.StandardRoles.ToList();
        foreach (var role in assignedRoles)
        {
            if (string.IsNullOrWhiteSpace(role) || role == "SuperAdmin" || (!isSuperAdmin && role == "CompanyAdmin"))
                continue;
            if (!roleKeys.Contains(role, StringComparer.Ordinal))
                roleKeys.Add(role);
        }

        if (isSuperAdmin && !roleKeys.Contains("CompanyAdmin", StringComparer.Ordinal))
            roleKeys.Add("CompanyAdmin");

        Roles = roleKeys.Select(role => (role, PortalRoleCatalog.GetTitle(role))).ToArray();
    }
}
