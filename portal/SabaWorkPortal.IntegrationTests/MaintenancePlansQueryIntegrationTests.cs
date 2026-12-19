using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Pages.Maintenance;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class MaintenancePlansQueryIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task PreventiveMaintenancePlans_LoadQueryTranslatesAndExecutesOnSqlServer()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("ConnectionStrings__Portal must target an isolated SQL Server QA database.");
        var scope = new TestCompanyScope(1);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var db = new PortalDbContext(options, scope);
        var model = new PlansModel(db);

        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "maintenance-plans-qa"),
             new Claim(ClaimTypes.Role, "SuperAdmin")], "MaintenancePlansIntegration"));
        var actionContext = new ActionContext(http, new RouteData(), new PageActionDescriptor());
        model.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), model.ModelState)
        };
        model.TempData = new TempDataDictionary(http, new TestTempDataProvider());
        model.Url = new UrlHelper(actionContext);

        var result = await model.OnGetAsync(null);

        Assert.IsType<PageResult>(result);
        Assert.NotNull(model.Assets);
        Assert.NotNull(model.Plans);
        Assert.NotNull(model.Users);
    }

    [Fact]
    public async Task MaintenanceDashboard_LoadQueryTranslatesAndExecutesOnSqlServer()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("ConnectionStrings__Portal must target an isolated SQL Server QA database.");
        var scope = new TestCompanyScope(1);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var db = new PortalDbContext(options, scope);
        var model = new IndexModel(db);

        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "maintenance-index-qa"),
             new Claim(ClaimTypes.Role, "SuperAdmin")], "MaintenanceIndexIntegration"));
        var actionContext = new ActionContext(http, new RouteData(), new PageActionDescriptor());
        model.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), model.ModelState)
        };
        model.TempData = new TempDataDictionary(http, new TestTempDataProvider());
        model.Url = new UrlHelper(actionContext);

        var result = await model.OnGetAsync();

        Assert.IsType<PageResult>(result);
        Assert.NotNull(model.Assets);
        Assert.NotNull(model.Plans);
        Assert.NotNull(model.Orders);
        Assert.NotNull(model.Kpis);
    }
}
