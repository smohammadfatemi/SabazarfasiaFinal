using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record PortalMenuDefinition(string Key, string Title, string Group, string Path);

public static class PortalMenuCatalog
{
    private static readonly (string Prefix, string Key)[] RestrictedPortalRoutes =
    [
        ("/Finance", "Finance"),
        ("/Sales", "Sales"),
        ("/Procurement", "Procurement"),
        ("/Maintenance", "Equipment"),
        ("/Personnel/Integration", "PersonnelIntegration"),
        ("/Personnel/Payroll", "Payroll"),
        ("/Personnel", "Personnel"),
        ("/Admin/Integrations", "Integrations"),
        ("/Admin/PasswordManagement", "Memberships")
    ];
    private static readonly (string Prefix, string Key)[] RestrictedCrmRoutes =
    [
        ("/CRM/Customers", "CRM"),
        ("/CRM/Opportunities", "CRM"),
        ("/CRM/TargetGroups", "CRM"),
        ("/CRM/Campaigns", "CRM"),
        ("/CRM/FollowUps", "CRM"),
        ("/CRM/PriceRequests", "CRM"),
        ("/CRM/Calls", "CrmAdmin"),
        ("/CRM/ImportCalls", "CrmAdmin"),
        ("/CRM/SalesReport", "CrmAdmin"),
        ("/CRM/Quotations", "Quotations"),
        ("/CRM/QuotationDetails", "Quotations"),
        ("/CRM/QuotationTemplate", "QuotationTemplates")
    ];

    public static readonly IReadOnlyList<PortalMenuDefinition> All =
    [
        new("Dashboard", "داشبورد", "فضای کاری", "/"),
        new("KnowledgeBase", "\u067e\u0627\u06cc\u06af\u0627\u0647 \u062f\u0627\u0646\u0634", "\u0641\u0636\u0627\u06cc \u06a9\u0627\u0631\u06cc", "/KnowledgeBase"),
        new("Requests", "درخواست‌های IT", "عملیات و پشتیبانی", "/Requests"),
        new("Technician", "میز کارشناسان", "عملیات و پشتیبانی", "/Technician"),
        new("Projects", "پروژه‌ها و وظایف", "عملیات و پشتیبانی", "/Projects"),
        new("CRM", "مدیریت ارتباط با مشتری", "فروش و ارتباط با مشتری", "/CRM"),
        new("Sales", "عملیات فروش و اسناد تجاری", "فروش و ارتباط با مشتری", "/Sales"),
        new("CrmAdmin", "مرکز تماس، ورود تماس‌ها و گزارش فروش", "فروش و ارتباط با مشتری", "/CRM/Calls"),
        new("Correspondence", "مکاتبات اداری", "عملیات اداری", "/Correspondence"),
        new("Equipment", "دفتر تجهیزات و اموال", "عملیات اداری", "/Equipment"),
        new("Suggestions", "نظام پیشنهادات و بهبود مستمر", "بهبود مستمر", "/Suggestions"),
        new("Payroll", "فیش حقوقی و آرشیو پرداخت", "منابع انسانی", "/Personnel/Payroll"),
        new("Quotations", "پیش‌فاکتورها", "فروش و ارتباط با مشتری", "/CRM/Quotations"),
        new("QuotationTemplates", "قالب پیش‌فاکتور", "فروش و ارتباط با مشتری", "/CRM/QuotationTemplate"),
        new("Finance", "\u062D\u0633\u0627\u0628\u200C\u0647\u0627\u06CC \u067E\u0631\u062F\u0627\u062E\u062A\u0646\u06CC", "\u0645\u0627\u0644\u06CC \u0648 \u062E\u0632\u0627\u0646\u0647\u200C\u062F\u0627\u0631\u06CC", "/Finance/Payables"),
        new("Procurement", "\u062A\u062F\u0627\u0631\u06A9\u0627\u062A \u0648 \u062E\u0631\u06CC\u062F", "\u0645\u062F\u06CC\u0631\u06CC\u062A \u0632\u0646\u062C\u06CC\u0631\u0647 \u062A\u0623\u0645\u06CC\u0646", "/Procurement/Suppliers"),
        new("Warehouse", "انبار و موجودی", "عملیات اداری", "/Warehouse"),
        new("Manufacturing", "تولید و بهای تمام‌شده", "عملیات تولید", "/Manufacturing"),
        new("Reports", "گزارش مدیریتی", "مدیریت سامانه", "/Reports"),
        new("Updates", "گزارش تغییرات و نسخه‌ها", "مدیریت سامانه", "/Reports/Updates"),
        new("Notes", "یادداشت و یادآوری", "ابزارهای شخصی", "/Notes"),
        new("Notifications", "اعلان‌ها", "ابزارهای شخصی", "/Notifications"),
        new("Messages", "پیام‌رسان داخلی", "ابزارهای شخصی", "/Messages"),
        new("Activity", "تاریخچه فعالیت", "مدیریت سامانه", "/Activity"),
        new("Memberships", "مدیریت کاربران", "مدیریت سامانه", "/Admin/Memberships"),
        new("UserGroups", "گروه‌ها و تیم‌های سازمانی", "مدیریت سامانه", "/Admin/UserGroups"),
        new("Integrations", "مرکز اتصال و یکپارچگی", "مدیریت سازمان", "/Admin/Integrations"),
        new("Personnel", "فهرست کارکنان", "منابع انسانی", "/Personnel"),
        new("PersonnelIntegration", "یکپارچه‌سازی منابع انسانی", "منابع انسانی", "/Personnel/Integration"),
        new("Branding", "تنظیمات ظاهر و لوگو", "مدیریت سامانه", "/Admin/Branding"),
        new("Profile", "پروفایل من", "حساب کاربری", "/Profile"),
        new("Roadmap", "نقشه راه توسعه", "مدیریت سامانه", "/Projects/Roadmap"),
        new("RolePermissions", "نقش‌ها و دسترسی منوها", "مدیریت سامانه", "/Admin/RolePermissions")
    ];

    public static bool IsKnownMenuKey(string menuKey) => All.Any(x => string.Equals(x.Key, menuKey, StringComparison.Ordinal));

    public static bool IsCrmArea(PathString path) =>
        path.StartsWithSegments(new PathString("/CRM"), StringComparison.OrdinalIgnoreCase);

    public static bool TryResolve(PathString path, out string menuKey)
    {
        if (path.StartsWithSegments(new PathString("/CRM/QuotationExport"), StringComparison.OrdinalIgnoreCase))
        {
            menuKey = "";
            return false;
        }

        if (path.StartsWithSegments(new PathString("/Personnel/PayrollManage"), StringComparison.OrdinalIgnoreCase))
        {
            menuKey = "Payroll";
            return true;
        }

        foreach (var route in RestrictedPortalRoutes)
        {
            if (path.StartsWithSegments(new PathString(route.Prefix), StringComparison.OrdinalIgnoreCase))
            {
                menuKey = route.Key;
                return true;
            }
        }

        foreach (var route in RestrictedCrmRoutes)
        {
            if (path.StartsWithSegments(new PathString(route.Prefix), StringComparison.OrdinalIgnoreCase))
            {
                menuKey = route.Key;
                return true;
            }
        }

        var value = path.Value ?? "/";
        var match = All
            .Where(x => x.Path == "/"
                ? value == "/"
                : x.Key == "CRM"
                    ? string.Equals(value, x.Path, StringComparison.OrdinalIgnoreCase)
                    : path.StartsWithSegments(new PathString(x.Path), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Path.Length)
            .FirstOrDefault();
        menuKey = match?.Key ?? "";
        return match is not null;
    }
}

public sealed class MenuPermissionService(PortalDbContext db, ICompanyScope companyScope)
{
    private string? _role;
    private Dictionary<string, bool>? _permissions;

    public async Task<string?> GetCurrentRoleAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (user.IsInRole("SuperAdmin")) return "SuperAdmin";
        if (_role is not null) return _role.Length == 0 ? null : _role;
        var companyId = companyScope.CompanyId;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || companyId <= 0 || string.IsNullOrWhiteSpace(userId))
        {
            _role = "";
            return null;
        }

        _role = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role)
            .SingleOrDefaultAsync(cancellationToken) ?? "";
        return _role.Length == 0 ? null : _role;
    }

    public async Task<bool> CanManageRolePermissionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        var role = await GetCurrentRoleAsync(user, cancellationToken);
        return role is "SuperAdmin" or "CompanyAdmin";
    }

    public async Task<bool> CanAccessAsync(ClaimsPrincipal user, string menuKey, CancellationToken cancellationToken = default)
    {
        if (!PortalMenuCatalog.IsKnownMenuKey(menuKey)) return false;
        if (user.IsInRole("SuperAdmin")) return true;
        var role = await GetCurrentRoleAsync(user, cancellationToken);
        if (role is null) return false;

        if (menuKey == "Updates") return true;
        if (menuKey == "KnowledgeBase") return true;
        if (menuKey == "Personnel")
            return role is "CompanyAdmin" or "HRManager";
        if (menuKey == "PersonnelIntegration")
            return role == "CompanyAdmin";
        if (menuKey == "Payroll") return role is "CompanyAdmin" or "HRManager";

        // Company administrators must retain access to their own administration surfaces.
        if (menuKey is "RolePermissions" or "Memberships" or "UserGroups" or "Branding" or "QuotationTemplates" or "Integrations" or "PersonnelIntegration")
            return role == "CompanyAdmin";
        if (menuKey == "CrmAdmin" && role != "CompanyAdmin")
            return false;
        if (menuKey == "Finance") return role is "CompanyAdmin" or "FinanceManager" or "CostAccountant";
        if (menuKey == "Procurement")
            return role is "CompanyAdmin" or "WarehouseManager" or "ProductionManager" or "FinanceManager" or "ProcurementManager" or "WarehouseStaff";

        if (menuKey == "Manufacturing")
            return role is "CompanyAdmin" or "ProductionManager" or "ProductionPlanner" or "WarehouseManager" or "WarehouseStaff" or "QualityManager" or "ProductionOperator" or "FinanceManager" or "CostAccountant";

        if (_permissions is null)
        {
            var companyId = companyScope.CompanyId;
            if (companyId is null) return false;
            _permissions = await db.CompanyMenuPermissions.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.Role == role)
                .ToDictionaryAsync(x => x.MenuKey, x => x.IsAllowed, cancellationToken);
        }

        // Existing roles retain access until an administrator explicitly saves a permission matrix.
        return !_permissions.TryGetValue(menuKey, out var allowed) || allowed;
    }

    public async Task<HashSet<string>> GetAllowedMenuKeysAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var menu in PortalMenuCatalog.All)
            if (await CanAccessAsync(user, menu.Key, cancellationToken))
                result.Add(menu.Key);
        return result;
    }
}

public sealed class MenuAuthorizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, MenuPermissionService permissions)
    {
        var isTenantBrandingAsset = context.Request.Path.StartsWithSegments("/Admin/Branding", StringComparison.OrdinalIgnoreCase)
            && string.Equals(context.Request.Query["handler"].ToString(), "Logo", StringComparison.OrdinalIgnoreCase);
        var menuKey = string.Empty;
        var hasMenuRoute = !isTenantBrandingAsset && PortalMenuCatalog.TryResolve(context.Request.Path, out menuKey);
        var isUnmappedCrmRoute = !isTenantBrandingAsset && PortalMenuCatalog.IsCrmArea(context.Request.Path) && !hasMenuRoute;
        var deniedByMenu = hasMenuRoute
            && !await permissions.CanAccessAsync(context.User, menuKey, context.RequestAborted);
        if (context.User.Identity?.IsAuthenticated == true
            && !isTenantBrandingAsset
            && (isUnmappedCrmRoute || deniedByMenu))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(
                "<!doctype html><html lang='fa' dir='rtl'><meta charset='utf-8'><title>عدم دسترسی</title>" +
                "<body style='font-family:Tahoma,sans-serif;background:#fff7ed;padding:3rem;color:#7c2d12'>" +
                "<h2>دسترسی به این بخش برای نقش کاربری شما فعال نیست.</h2>" +
                "<p>مسیر درخواستی در فهرست مجاز سامانه ثبت نشده یا دسترسی آن برای نقش شما فعال نیست.</p>" +
                "<a href='/'>بازگشت به داشبورد</a></body></html>",
                context.RequestAborted);
            return;
        }

        await next(context);
    }
}
