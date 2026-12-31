namespace SabaWorkPortal.Services;

public static class PortalMenuAccessPolicy
{
    private static readonly HashSet<string> CompanyAdminOnlyMenus = new(StringComparer.Ordinal)
    {
        "RolePermissions", "Memberships", "UserGroups", "Branding",
        "QuotationTemplates", "Integrations", "PersonnelIntegration", "CrmAdmin"
    };

    public static bool CanAccess(
        string role,
        string menuKey,
        IReadOnlyDictionary<string, bool> explicitPermissions)
    {
        if (!PortalMenuCatalog.IsKnownMenuKey(menuKey))
            return false;

        if (role == "SuperAdmin")
            return true;

        if (CompanyAdminOnlyMenus.Contains(menuKey))
            return role == "CompanyAdmin";

        // A saved company/role permission must override the default role matrix.
        if (explicitPermissions.TryGetValue(menuKey, out var explicitlyAllowed))
            return explicitlyAllowed;

        return menuKey switch
        {
            "Updates" or "KnowledgeBase" => true,
            "Personnel" => role is "CompanyAdmin" or "HRManager",
            "Payroll" => role is "CompanyAdmin" or "HRManager",
            "Finance" => role is "CompanyAdmin" or "FinanceManager" or "CostAccountant",
            "ForeignTrade" => role is "CompanyAdmin" or "FinanceManager" or "ProcurementManager" or "WarehouseManager",
            "Quality" => role is "CompanyAdmin" or "QualityManager" or "DocumentController",
            "Procurement" => role is "CompanyAdmin" or "WarehouseManager" or "ProductionManager"
                or "FinanceManager" or "ProcurementManager" or "WarehouseStaff",
            "Manufacturing" => role is "CompanyAdmin" or "ProductionManager" or "ProductionPlanner"
                or "WarehouseManager" or "WarehouseStaff" or "QualityManager"
                or "ProductionOperator" or "FinanceManager" or "CostAccountant",
            _ => true
        };
    }
}
