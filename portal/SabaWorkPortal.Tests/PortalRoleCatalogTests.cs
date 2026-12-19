using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalRoleCatalogTests
{
    [Fact]
    public void StandardRoles_ContainsEveryOperationalRole()
    {
        var expected = new[]
        {
            "Employee", "Technician", "WarehouseStaff", "WarehouseManager",
            "HRManager", "ProductionManager", "ProductionPlanner", "ProductionOperator",
            "QualityManager", "DocumentController", "FinanceManager", "CostAccountant",
            "ProcurementManager"
        };

        Assert.Equal(expected, PortalRoleCatalog.StandardRoles);
        Assert.DoesNotContain("SuperAdmin", PortalRoleCatalog.StandardRoles);
        Assert.DoesNotContain("CompanyAdmin", PortalRoleCatalog.StandardRoles);
    }

    [Theory]
    [InlineData("Employee", "کارمند")]
    [InlineData("FinanceManager", "مدیر مالی")]
    [InlineData("CostAccountant", "حسابدار بهای تمام‌شده")]
    [InlineData("CompanyAdmin", "مدیر شرکت")]
    public void GetTitle_ReturnsPersianRoleTitle(string role, string expected)
    {
        Assert.Equal(expected, PortalRoleCatalog.GetTitle(role));
    }
}
