using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Pages.Personnel;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class PersonnelAnalyticsQueryIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public async Task PersonnelAnalytics_LoadsDepartmentMetricsOnSqlServer()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("ConnectionStrings__Portal must target an isolated SQL Server QA database.");
        var scope = new TestCompanyScope(1);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var db = new PortalDbContext(options, scope);
        var model = new AnalyticsModel(db);

        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "personnel-analytics-qa"),
             new Claim(ClaimTypes.Role, "SuperAdmin")], "PersonnelAnalyticsIntegration"));
        var actionContext = new ActionContext(http, new RouteData(), new PageActionDescriptor());
        model.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), model.ModelState)
        };

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.NotNull(model.Departments);
        Assert.NotNull(model.HiringTrend);
        Assert.Equal(12, model.HiringTrend.Count);
    }
}
