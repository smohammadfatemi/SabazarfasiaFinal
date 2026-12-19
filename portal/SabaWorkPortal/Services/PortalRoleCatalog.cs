namespace SabaWorkPortal.Services;

public static class PortalRoleCatalog
{
    public static readonly IReadOnlyList<string> StandardRoles =
    [
        "Employee",
        "Technician",
        "WarehouseStaff",
        "WarehouseManager",
        "HRManager",
        "ProductionManager",
        "ProductionPlanner",
        "ProductionOperator",
        "QualityManager",
        "DocumentController",
        "FinanceManager",
        "CostAccountant",
        "ProcurementManager"
    ];

    public static string GetTitle(string role) => role switch
    {
        "Employee" => "کارمند",
        "Technician" => "کارشناس فناوری اطلاعات",
        "WarehouseStaff" => "انباردار",
        "WarehouseManager" => "مدیر انبار",
        "HRManager" => "مدیر منابع انسانی",
        "ProductionManager" => "مدیر تولید",
        "ProductionPlanner" => "برنامه‌ریز تولید",
        "ProductionOperator" => "اپراتور تولید",
        "QualityManager" => "مدیر کیفیت",
        "DocumentController" => "کارشناس کنترل مدارک",
        "FinanceManager" => "مدیر مالی",
        "CostAccountant" => "حسابدار بهای تمام‌شده",
        "ProcurementManager" => "مدیر تدارکات",
        "CompanyAdmin" => "مدیر شرکت",
        _ => role
    };
}
