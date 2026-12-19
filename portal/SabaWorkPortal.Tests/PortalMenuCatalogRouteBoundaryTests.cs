using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuCatalogRouteBoundaryTests
{
    [Theory]
    [InlineData("/FinanceFake/BankAccounts")]
    [InlineData("/Salesman/Orders")]
    [InlineData("/PersonnelExtra/Payroll")]
    [InlineData("/Admin/IntegrationsExtra")]
    public void TryResolve_DoesNotMatchLookalikePathPrefixes(string path)
    {
        Assert.False(PortalMenuCatalog.TryResolve(new PathString(path), out _));
    }

    [Fact]
    public void UnknownCrmRoute_IsStillRecognizedAsCrmAreaButNotMapped()
    {
        var path = new PathString("/CRM/UnregisteredEndpoint");
        Assert.True(PortalMenuCatalog.IsCrmArea(path));
        Assert.False(PortalMenuCatalog.TryResolve(path, out _));
    }

    [Fact]
    public void UnknownMenuKey_IsRejected()
    {
        Assert.False(PortalMenuCatalog.IsKnownMenuKey("UnregisteredSensitiveMenu"));
        Assert.False(PortalMenuCatalog.IsKnownMenuKey(""));
    }
}
