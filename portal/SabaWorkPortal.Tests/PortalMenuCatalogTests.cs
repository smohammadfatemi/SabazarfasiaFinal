[Reading 40 lines from start (total: 40 lines, 0 remaining)]

using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuCatalogTests
{
    [Theory]
    [InlineData("/CRM/Quotations", "Quotations")]
    [InlineData("/CRM/QuotationDetails", "Quotations")]
    [InlineData("/CRM/QuotationDetails/42", "Quotations")]
    [InlineData("/CRM/QuotationTemplate", "QuotationTemplates")]
    [InlineData("/CRM/Calls", "CrmAdmin")]
    [InlineData("/CRM/ImportCalls", "CrmAdmin")]
    [InlineData("/CRM/SalesReport", "CrmAdmin")]
    [InlineData("/CRM/Customers", "CRM")]
    [InlineData("/CRM/Customers/42", "CRM")]
    [InlineData("/Correspondence", "Correspondence")]
    [InlineData("/Personnel/Payroll", "Payroll")]
    [InlineData("/Personnel/Payroll/Details", "Payroll")]
    [InlineData("/Personnel/PayrollManage", "Payroll")]
    [InlineData("/Admin/Branding", "Branding")]
    public void Resolve_maps_operational_routes_to_their_permission_key(string route, string expectedKey)
    {
        var resolved = PortalMenuCatalog.TryResolve(new PathString(route), out var actualKey);

        Assert.True(resolved);
        Assert.Equal(expectedKey, actualKey);
    }

    [Fact]
    public void Resolve_does_not_treat_a_similarly_named_route_as_a_quotation_route()
    {
        var resolved = PortalMenuCatalog.TryResolve(new PathString("/CRM/QuotationExport"), out _);

        Assert.False(resolved);
        Assert.True(PortalMenuCatalog.IsCrmArea(new PathString("/CRM/QuotationExport")));
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]

Note: you've used 90% of this month's Desktop Commander usage. Visit https://mcp.desktopcommander.app/ to learn more about usage and resets.