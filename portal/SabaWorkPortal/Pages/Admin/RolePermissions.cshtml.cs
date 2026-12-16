using System.Data;
using System.Globalization;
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
        ["Employee", "Technician", "WarehouseStaff", "WarehouseManager", "KnowledgeReviewer", "KnowledgeApprover"];

    public IReadOnlyList<PortalMenuDefinition> Menus => PortalMenuCatalog.All
        .Where(x => x.Key is not ("RolePermissions" or "Memberships" or "Branding")
            && (SelectedRole == "CompanyAdmin" || x.Key != "CrmAdmin"))
        .ToArray();

    public IReadOnlyList<(string Key, string Title)> Roles { get; private set; } = [];
    public string? Message { get; private set; }
    public bool IsEnglish => CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);

    private static readonly IReadOnlyDictionary<string, string> EnglishTitles = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Dashboard"] = "Dashboard", ["KnowledgeBase"] = "Knowledge Base", ["Forms"] = "Organization Forms",
        ["Requests"] = "Service Requests", ["Technician"] = "IT Support Desk", ["Projects"] = "Projects & Tasks",
        ["CRM"] = "Sales & Customers", ["CrmAdmin"] = "CRM Administration", ["Correspondence"] = "Correspondence",
        ["Equipment"] = "Equipment & Assets", ["Suggestions"] = "Suggestions & Continuous Improvement",
        ["Payroll"] = "Payroll", ["Quotations"] = "Sales Quotations", ["QuotationTemplates"] = "Quotation Templates",
        ["Finance"] = "Finance & Accounting", ["Procurement"] = "Procurement & Purchasing", ["Warehouse"] = "Warehouse & Inventory",
        ["Manufacturing"] = "Manufacturing & Costing", ["Reports"] = "Management Reports", ["Updates"] = "Release Notes",
        ["Notes"] = "Notes & Reminders", ["Notifications"] = "Notifications", ["Messages"] = "Internal Messages",
        ["Activity"] = "Activity History", ["Memberships"] = "User Management", ["UserGroups"] = "User Groups & Teams",
        ["Integrations"] = "Integrations Hub", ["Personnel"] = "Employee Directory", ["PersonnelIntegration"] = "HR Integration",
        ["Branding"] = "Branding & Appearance", ["Profile"] = "My Profile", ["Roadmap"] = "Development Roadmap",
        ["RolePermissions"] = "Role Permissions"
    };

    private static readonly IReadOnlyDictionary<string, string> EnglishGroups = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Dashboard"] = "Workspace & Insights", ["KnowledgeBase"] = "Workspace & Insights", ["Forms"] = "Organization Forms",
        ["Requests"] = "Operations & Support", ["Technician"] = "Operations & Support", ["Projects"] = "Projects & Tasks",
        ["CRM"] = "Sales & Customers", ["CrmAdmin"] = "Sales & Customers", ["Quotations"] = "Sales & Customers",
        ["QuotationTemplates"] = "Sales & Customers", ["Correspondence"] = "Administration & Correspondence",
        ["Equipment"] = "Assets & Supply Chain", ["Warehouse"] = "Assets & Supply Chain", ["Procurement"] = "Assets & Supply Chain",
        ["Suggestions"] = "Continuous Improvement", ["Payroll"] = "Human Resources", ["Personnel"] = "Human Resources",
        ["PersonnelIntegration"] = "Human Resources", ["Finance"] = "Finance & Treasury",
        ["Manufacturing"] = "Manufacturing & Operations", ["Reports"] = "Reporting & Analytics", ["Updates"] = "Reporting & Analytics",
        ["Notes"] = "Personal Workspace", ["Notifications"] = "Personal Workspace", ["Messages"] = "Communication",
        ["Activity"] = "System Administration", ["Memberships"] = "System Administration", ["UserGroups"] = "System Administration",
        ["Integrations"] = "System Administration", ["Branding"] = "System Administration", ["Profile"] = "Account",
        ["Roadmap"] = "Projects & Tasks", ["RolePermissions"] = "System Administration"
    };

    public string MenuTitle(PortalMenuDefinition menu) =>
        IsEnglish ? EnglishTitles.GetValueOrDefault(menu.Key, menu.Key) : menu.Title;

    public string MenuGroup(PortalMenuDefinition menu) =>
        IsEnglish ? EnglishGroups.GetValueOrDefault(menu.Key, "Other") : menu.Group;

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
        if (IsEnglish && !string.IsNullOrWhiteSpace(Message)) Message = "Menu permissions were saved successfully.";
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
            Description = "دسترسی منوهای نقش " + SelectedRole + " به‌روزرسانی شد.",
            EntityType = "CompanyMenuPermission",
            EntityId = SelectedRole,
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["RolePermissionsNotice"] = IsEnglish ? "Menu permissions were saved successfully." : "دسترسی‌های نقش با موفقیت ذخیره شد.";
        return RedirectToPage(new { selectedRole = SelectedRole });
    }

    private async Task LoadRolesAsync(CancellationToken cancellationToken)
    {
        var isSuperAdmin = (await permissionService.GetCurrentRoleAsync(User, cancellationToken)) == "SuperAdmin";
        Roles = isSuperAdmin
            ? StandardRoles.Append("CompanyAdmin").Select(x => (x, RoleTitle(x, IsEnglish))).ToArray()
            : StandardRoles.Select(x => (x, RoleTitle(x, IsEnglish))).ToArray();
    }

    private static string RoleTitle(string role, bool isEnglish) => isEnglish ? role switch
    {
        "Employee" => "Employee", "Technician" => "IT Technician", "WarehouseStaff" => "Warehouse Staff",
        "WarehouseManager" => "Warehouse Manager", "KnowledgeReviewer" => "Knowledge Reviewer", "KnowledgeApprover" => "Knowledge Approver", "CompanyAdmin" => "Company Administrator", _ => role
    } : role switch
    {
        "Employee" => "\u06a9\u0627\u0631\u0645\u0646\u062f",
        "Technician" => "\u06a9\u0627\u0631\u0634\u0646\u0627\u0633 \u0641\u0646\u0627\u0648\u0631\u06cc \u0627\u0637\u0644\u0627\u0639\u0627\u062a",
        "WarehouseStaff" => "\u0627\u0646\u0628\u0627\u0631\u062f\u0627\u0631",
        "WarehouseManager" => "\u0645\u062f\u06cc\u0631 \u0627\u0646\u0628\u0627\u0631",
        "CompanyAdmin" => "\u0645\u062f\u06cc\u0631 \u0634\u0631\u06a9\u062a",
        _ => role
    };
}