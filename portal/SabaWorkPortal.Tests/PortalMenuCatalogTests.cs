using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuCatalogTests
{
    [Theory]
    [InlineData("/Finance/BankAccounts", "Finance")]
    [InlineData("/Finance/Cashboxes", "Finance")]
    [InlineData("/Sales/Orders", "Sales")]
    [InlineData("/Personnel/Payroll", "Payroll")]
    [InlineData("/Personnel/Integration", "PersonnelIntegration")]
    [InlineData("/Admin/Integrations", "Integrations")]
    [InlineData("/Admin/PasswordManagement", "Memberships")]
    [InlineData("/CRM/Quotations", "Quotations")]
    [InlineData("/CRM/QuotationTemplate", "QuotationTemplates")]
    public void TryResolve_MapsRestrictedRoutesToExpectedPermission(string path, string expectedKey)
    {
        Assert.True(PortalMenuCatalog.TryResolve(new PathString(path), out var actualKey));
        Assert.Equal(expectedKey, actualKey);
    }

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
