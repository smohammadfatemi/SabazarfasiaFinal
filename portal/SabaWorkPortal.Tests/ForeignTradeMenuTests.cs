using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignTradeMenuTests
{
    [Fact]
    public void ForeignTradeRouteResolvesToDedicatedMenu()
    {
        Assert.True(PortalMenuCatalog.TryResolve(new PathString("/ForeignTrade/Index"), out var key));
        Assert.Equal("ForeignTrade", key);
        Assert.True(PortalMenuCatalog.IsKnownMenuKey(key));
    }

    [Theory]
    [InlineData("CompanyAdmin", true)]
    [InlineData("FinanceManager", true)]
    [InlineData("ProcurementManager", true)]
    [InlineData("WarehouseManager", true)]
    [InlineData("Technician", false)]
    public void ForeignTradeMenuUsesRoleAccessPolicy(string role, bool expected)
    {
        var permissions = new Dictionary<string, bool>(StringComparer.Ordinal);
        Assert.Equal(expected, PortalMenuAccessPolicy.CanAccess(role, "ForeignTrade", permissions));
    }

    [Fact]
    public void QualityRouteResolvesToDocumentControlMenu()
    {
        Assert.True(PortalMenuCatalog.TryResolve(new PathString("/Forms"), out var key));
        Assert.Equal("Quality", key);
        Assert.True(PortalMenuCatalog.IsKnownMenuKey(key));
    }

    [Theory]
    [InlineData("CompanyAdmin", true)]
    [InlineData("QualityManager", true)]
    [InlineData("DocumentController", true)]
    [InlineData("Technician", false)]
    public void QualityMenuUsesRoleAccessPolicy(string role, bool expected)
    {
        var permissions = new Dictionary<string, bool>(StringComparer.Ordinal);
        Assert.Equal(expected, PortalMenuAccessPolicy.CanAccess(role, "Quality", permissions));
    }
}
