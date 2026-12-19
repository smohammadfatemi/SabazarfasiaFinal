namespace SabaWorkPortal.Services;

public static class ManufacturingStageAccess
{
    public static IReadOnlySet<string> GetAllowedStages(string? companyRole, bool isSuperAdmin)
    {
        var stages = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "dashboard" };
        if (isSuperAdmin)
            return new HashSet<string>(new[] { "dashboard", "engineering", "orders", "execution", "traceability", "costing", "improvement", "planning" }, StringComparer.OrdinalIgnoreCase);

        switch (companyRole)
        {
            case "CompanyAdmin":
                stages.UnionWith(["engineering", "orders", "execution", "traceability", "costing", "improvement", "planning"]);
                break;
            case "ProductionManager":
                stages.UnionWith(["engineering", "orders", "execution", "traceability", "improvement", "planning"]);
                break;
            case "ProductionPlanner":
                stages.UnionWith(["engineering", "orders", "traceability", "planning"]);
                break;
            case "ProductionOperator":
            case "WarehouseManager":
            case "WarehouseStaff":
                stages.UnionWith(["execution", "traceability"]);
                break;
            case "QualityManager":
                stages.UnionWith(["engineering", "execution", "traceability", "improvement"]);
                break;
            case "FinanceManager":
            case "CostAccountant":
                stages.UnionWith(["traceability", "costing"]);
                break;
        }

        return stages;
    }
}
