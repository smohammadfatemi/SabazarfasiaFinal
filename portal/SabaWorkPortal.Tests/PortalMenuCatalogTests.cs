using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuCatalogTests
{
    [Theory]
    [InlineData("/Sales", "Sales")]
    [InlineData("/Sales/Registers", "Sales")]
    [InlineData("/CRM/Quotations", "Quotations")]
    [InlineData("/CRM/QuotationDetails", "Quotations")]
    [InlineData("/CRM/QuotationDetails/42", "Quotations")]
    [InlineData("/CRM/QuotationTemplate", "QuotationTemplates")]
    [InlineData("/CRM/Calls", "CrmAdmin")]
    [InlineData("/CRM/IssabelConnection", "CrmAdmin")]
    [InlineData("/CRM/ImportCalls", "CrmAdmin")]
    [InlineData("/CRM/SalesReport", "CrmAdmin")]
    [InlineData("/CRM/Contacts", "CRM")]
    [InlineData("/CRM/ContactGroups", "CRM")]
    [InlineData("/CRM/Customers", "CRM")]
    [InlineData("/CRM/Customers/42", "CRM")]
    [InlineData("/Correspondence", "Correspondence")]
    [InlineData("/Personnel/Payroll", "Payroll")]
    [InlineData("/Personnel/Payroll/Details", "Payroll")]
    [InlineData("/Personnel/PayrollManage", "Payroll")]
    [InlineData("/Admin/Branding", "Branding")]
    [InlineData("/Admin/Integrations", "Integrations")]
    [InlineData("/Admin/Integrations/42", "Integrations")]
    [InlineData("/Finance/Payables", "Finance")]
    [InlineData("/Procurement/Suppliers", "Procurement")]
    [InlineData("/Procurement/Requests/42", "Procurement")]
    [InlineData("/Maintenance/Assets", "Equipment")]
    [InlineData("/Maintenance/WorkOrders", "Equipment")]
    [InlineData("/Maintenance/SpareParts", "Equipment")]
    [InlineData("/Maintenance/ReturnToService", "Equipment")]
    [InlineData("/Personnel", "Personnel")]
    [InlineData("/Personnel/Leave", "Personnel")]
    [InlineData("/Personnel/Orders", "Personnel")]
    [InlineData("/Personnel/Integration", "PersonnelIntegration")]
    public void Resolve_maps_operational_routes_to_their_permission_key(string route, string expectedKey)
    {
        var resolved = PortalMenuCatalog.TryResolve(new PathString(route), out var actualKey);

        Assert.True(resolved);
        Assert.Equal(expectedKey, actualKey);
    }

    [Fact]
    public void Admin_and_personnel_permission_labels_are_persian()
    {
        Assert.Contains(PortalMenuCatalog.All, x => x.Key == "Sales" && x.Title == "عملیات فروش و اسناد تجاری" && x.Group == "فروش و ارتباط با مشتری");
        Assert.Contains(PortalMenuCatalog.All, x => x.Key == "Integrations" && x.Title == "مرکز اتصال و یکپارچگی" && x.Group == "مدیریت سازمان");
        Assert.Contains(PortalMenuCatalog.All, x => x.Key == "Personnel" && x.Title == "فهرست کارکنان" && x.Group == "منابع انسانی");
        Assert.Contains(PortalMenuCatalog.All, x => x.Key == "PersonnelIntegration" && x.Title == "یکپارچه‌سازی منابع انسانی" && x.Group == "منابع انسانی");
    }

    [Fact]
    public void Resolve_does_not_treat_a_similarly_named_route_as_a_quotation_route()
    {
        var resolved = PortalMenuCatalog.TryResolve(new PathString("/CRM/QuotationExport"), out _);

        Assert.False(resolved);
        Assert.True(PortalMenuCatalog.IsCrmArea(new PathString("/CRM/QuotationExport")));
    }
}
