using System.Collections;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Companies;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SuperAdminCompanySelectionTests
{
    private sealed class EmptyCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }

    private static async Task<(ServiceProvider Provider, SelectModel Model)> CreateAsync(bool superAdmin)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICompanyScope, EmptyCompanyScope>();
        services.AddDbContext<PortalDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        db.Companies.AddRange(
            new Company { Name = "شرکت الف", Code = "COMP-A", IsActive = true },
            new Company { Name = "شرکت ب", Code = "COMP-B", IsActive = true },
            new Company { Name = "شرکت غیرفعال", Code = "COMP-X", IsActive = false });
        await db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "global-admin"),
            new(ClaimTypes.Name, "global-admin")
        };
        if (superAdmin) claims.Add(new Claim(ClaimTypes.Role, "SuperAdmin"));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };
        var model = new SelectModel(db)
        {
            PageContext = new PageContext(new ActionContext(
                httpContext,
                new Microsoft.AspNetCore.Routing.RouteData(),
                new PageActionDescriptor()))
        };
        // Keep the async scope alive for the lifetime of this test via the provider's scoped DbContext.
        return (provider, model);
    }

    [Fact]
    public async Task SuperAdmin_CanSeeAndSelectAnyActiveCompanyWithoutMembership()
    {
        var (provider, model) = await CreateAsync(superAdmin: true);
        await using (provider)
        {
            await model.OnGetAsync();
            Assert.Equal(2, model.Companies.Count);
            Assert.Contains(model.Companies, c => c.Code == "COMP-A");
            Assert.Contains(model.Companies, c => c.Code == "COMP-B");
            Assert.DoesNotContain(model.Companies, c => c.Code == "COMP-X");

            var result = await model.OnPostAsync(model.Companies.Single(c => c.Code == "COMP-B").Id);
            var redirect = Assert.IsType<RedirectToPageResult>(result);
            Assert.Equal("/Index", redirect.PageName);
            Assert.Contains("ActiveCompany=", model.PageContext.HttpContext.Response.Headers.SetCookie.ToString());
        }
    }

    [Fact]
    public async Task OrdinaryUser_CannotSelectCompanyWithoutActiveMembership()
    {
        var (provider, model) = await CreateAsync(superAdmin: false);
        await using (provider)
        {
            var result = await model.OnPostAsync(1);
            Assert.IsType<PageResult>(result);
            Assert.False(model.ModelState.IsValid);
            Assert.Empty(model.Companies);
        }
    }
    [Fact]
    public async Task CompanyContextMiddleware_AllowsSuperAdminOnlyIntoActiveCompanies()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICompanyScope, EmptyCompanyScope>();
        services.AddDbContext<PortalDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        db.Companies.AddRange(
            new Company { Name = "فعال", Code = "ACTIVE", IsActive = true },
            new Company { Name = "غیرفعال", Code = "INACTIVE", IsActive = false });
        await db.SaveChangesAsync();

        var activeId = await db.Companies.Where(c => c.Code == "ACTIVE").Select(c => c.Id).SingleAsync();
        var inactiveId = await db.Companies.Where(c => c.Code == "INACTIVE").Select(c => c.Id).SingleAsync();
        var middleware = new CompanyContextMiddleware(_ => Task.CompletedTask);

        var activeContext = CreateAdminContext(scope.ServiceProvider, activeId);
        await middleware.InvokeAsync(activeContext);
        Assert.Equal(activeId.ToString(), activeContext.User.FindFirst("company_id")?.Value);
        Assert.Equal(200, activeContext.Response.StatusCode);

        var inactiveContext = CreateAdminContext(scope.ServiceProvider, inactiveId);
        await middleware.InvokeAsync(inactiveContext);
        Assert.Null(inactiveContext.User.FindFirst("company_id"));
        Assert.Equal("/Companies/Select", inactiveContext.Response.Headers.Location.ToString());
    }

    private sealed class TestRequestCookiesFeature(IRequestCookieCollection cookies) : IRequestCookiesFeature
    {
        public IRequestCookieCollection Cookies { get; set; } = cookies;
    }

    private sealed class TestRequestCookieCollection(Dictionary<string, string> values) : IRequestCookieCollection
    {
        public string? this[string key] => values.TryGetValue(key, out var value) ? value : null;
        public ICollection<string> Keys => values.Keys;
        public int Count => values.Count;
        public bool ContainsKey(string key) => values.ContainsKey(key);
        public bool TryGetValue(string key, out string value) => values.TryGetValue(key, out value!);
        public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static DefaultHttpContext CreateAdminContext(IServiceProvider services, int companyId)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "global-admin"),
                new Claim(ClaimTypes.Role, "SuperAdmin")
            }, "Test"))
        };
        context.Features.Set<IRequestCookiesFeature>(new TestRequestCookiesFeature(
            new TestRequestCookieCollection(new Dictionary<string, string>
            {
                ["ActiveCompany"] = companyId.ToString()
            })));
        return context;
    }

}
