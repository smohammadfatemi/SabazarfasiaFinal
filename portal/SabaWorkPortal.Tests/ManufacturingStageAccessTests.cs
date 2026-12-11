using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ManufacturingStageAccessTests
{
    [Theory]
    [InlineData("CompanyAdmin", "costing", true)]
    [InlineData("ProductionManager", "improvement", true)]
    [InlineData("ProductionManager", "costing", false)]
    [InlineData("ProductionPlanner", "orders", true)]
    [InlineData("ProductionPlanner", "execution", false)]
    [InlineData("ProductionOperator", "execution", true)]
    [InlineData("ProductionOperator", "orders", false)]
    [InlineData("WarehouseStaff", "traceability", true)]
    [InlineData("WarehouseStaff", "engineering", false)]
    [InlineData("QualityManager", "improvement", true)]
    [InlineData("FinanceManager", "costing", true)]
    [InlineData("FinanceManager", "engineering", false)]
    [InlineData("CostAccountant", "costing", true)]
    public void CompanyRoleGetsOnlyItsManufacturingWorkspaces(string role, string stage, bool expected)
    {
        var allowed = ManufacturingStageAccess.GetAllowedStages(role, isSuperAdmin: false);
        Assert.Equal(expected, allowed.Contains(stage));
    }

    [Fact]
    public void SuperAdminCanAccessEveryManufacturingWorkspace()
    {
        var allowed = ManufacturingStageAccess.GetAllowedStages(null, isSuperAdmin: true);
        Assert.Contains("dashboard", allowed);
        Assert.Contains("engineering", allowed);
        Assert.Contains("orders", allowed);
        Assert.Contains("execution", allowed);
        Assert.Contains("traceability", allowed);
        Assert.Contains("costing", allowed);
        Assert.Contains("improvement", allowed);
    }
}
