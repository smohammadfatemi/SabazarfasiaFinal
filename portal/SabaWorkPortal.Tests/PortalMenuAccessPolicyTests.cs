using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuAccessPolicyTests
{
    [Fact]
    public void ExplicitDeny_OverridesDefaultFinanceRoleGrant()
    {
        var permissions = new Dictionary<string, bool> { ["Finance"] = false };

        Assert.False(PortalMenuAccessPolicy.CanAccess("FinanceManager", "Finance", permissions));
    }

    [Fact]
    public void ExplicitGrant_OverridesDefaultFinanceRoleRestriction()
    {
        var permissions = new Dictionary<string, bool> { ["Finance"] = true };

        Assert.True(PortalMenuAccessPolicy.CanAccess("Employee", "Finance", permissions));
    }

    [Fact]
    public void MissingFinancePermission_UsesLeastPrivilegeDefault()
    {
        Assert.False(PortalMenuAccessPolicy.CanAccess("Employee", "Finance", new Dictionary<string, bool>()));
        Assert.True(PortalMenuAccessPolicy.CanAccess("FinanceManager", "Finance", new Dictionary<string, bool>()));
    }

    [Fact]
    public void ExplicitPermission_CannotGrantCompanyAdminOnlySurface()
    {
        var permissions = new Dictionary<string, bool>
        {
            ["Integrations"] = true,
            ["CrmAdmin"] = true,
            ["RolePermissions"] = true
        };

        Assert.False(PortalMenuAccessPolicy.CanAccess("Employee", "Integrations", permissions));
        Assert.False(PortalMenuAccessPolicy.CanAccess("Employee", "CrmAdmin", permissions));
        Assert.False(PortalMenuAccessPolicy.CanAccess("Employee", "RolePermissions", permissions));
        Assert.True(PortalMenuAccessPolicy.CanAccess("CompanyAdmin", "Integrations", permissions));
    }

    [Fact]
    public void ExplicitDeny_CanDisableNormallyPublicMenu()
    {
        var permissions = new Dictionary<string, bool> { ["KnowledgeBase"] = false };

        Assert.False(PortalMenuAccessPolicy.CanAccess("Employee", "KnowledgeBase", permissions));
    }

    [Fact]
    public void UnknownMenuKey_IsAlwaysDenied()
    {
        Assert.False(PortalMenuAccessPolicy.CanAccess(
            "CompanyAdmin", "UnregisteredMenu", new Dictionary<string, bool>()));
    }

    [Fact]
    public void SuperAdmin_BypassesKnownMenuPermissions()
    {
        var permissions = new Dictionary<string, bool> { ["Finance"] = false };

        Assert.True(PortalMenuAccessPolicy.CanAccess("SuperAdmin", "Finance", permissions));
    }
}
