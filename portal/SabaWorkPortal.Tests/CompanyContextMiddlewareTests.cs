using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyContextMiddlewareTests
{
    private sealed class FixedCompanyScope(int companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static ServiceProvider CreateServices(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<PortalDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddSingleton<ICompanyScope>(new FixedCompanyScope(17));
        return services.BuildServiceProvider();
    }

    private static DefaultHttpContext CreateAuthenticatedContext(IServiceProvider services, string cookieValue, bool isSuperAdmin = false)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "user-1"),
            new("company_id", "999"),
            new("company_name", "Stale company")
        };
        if (isSuperAdmin)
            claims.Add(new Claim(ClaimTypes.Role, "SuperAdmin"));

        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"))
        };

        context.Request.Path = "/Dashboard";
        context.Request.Headers.Cookie = $"ActiveCompany={cookieValue}";
        return context;
    }

    private static async Task SeedCompanyAsync(IServiceProvider services, int companyId, bool companyActive, bool membershipActive)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var company = new Company
        {
            Id = companyId,
            Name = $"Company {companyId}",
            Code = $"C{companyId}",
            IsActive = companyActive
        };

        db.Companies.Add(company);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = "user-1",
            CompanyId = companyId,
            Role = "Employee",
            IsActive = membershipActive,
            Company = company
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ValidMembership_AddsOnlyServerValidatedCompanyClaims()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyAsync(services, 17, companyActive: true, membershipActive: true);
        var context = CreateAuthenticatedContext(services, "17");
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal("17", context.User.FindFirst("company_id")?.Value);
        Assert.Equal("Company 17", context.User.FindFirst("company_name")?.Value);
        Assert.DoesNotContain(context.User.FindAll("company_id"), claim => claim.Value == "999");
    }

    [Fact]
    public async Task ValidMembership_RemovesStaleTenantClaimsFromEveryIdentity()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyAsync(services, 17, companyActive: true, membershipActive: true);
        var context = CreateAuthenticatedContext(services, "17");
        context.User.AddIdentity(new ClaimsIdentity(
        [
            new Claim("company_id", "888"),
            new Claim("company_name", "Stale secondary company")
        ], authenticationType: "Secondary"));

        var middleware = new CompanyContextMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(context);

        Assert.Equal("17", Assert.Single(context.User.FindAll("company_id")).Value);
        Assert.Equal("Company 17", Assert.Single(context.User.FindAll("company_name")).Value);
    }

    [Fact]
    public async Task MissingMembership_RejectsForgedCompanyCookieAndRedirectsToPicker()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyAsync(services, 17, companyActive: true, membershipActive: true);
        var context = CreateAuthenticatedContext(services, "18");
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal("/Companies/Select", context.Response.Headers.Location.ToString());
        Assert.Null(context.User.FindFirst("company_id"));
        Assert.Null(context.User.FindFirst("company_name"));
        Assert.Contains("ActiveCompany=", context.Response.Headers.SetCookie.ToString());
    }

    [Fact]
    public async Task InactiveMembership_CannotActivateCompanyContext()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyAsync(services, 17, companyActive: true, membershipActive: false);
        var context = CreateAuthenticatedContext(services, "17");
        var middleware = new CompanyContextMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Null(context.User.FindFirst("company_id"));
    }

    [Fact]
    public async Task InactiveCompany_CannotActivateCompanyContext()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyAsync(services, 17, companyActive: false, membershipActive: true);
        var context = CreateAuthenticatedContext(services, "17");
        var middleware = new CompanyContextMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Null(context.User.FindFirst("company_id"));
    }

    [Fact]
    public async Task MalformedCompanyCookie_IsRejected()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = CreateAuthenticatedContext(services, "not-an-id");
        var middleware = new CompanyContextMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Null(context.User.FindFirst("company_id"));
    }

    private static async Task SeedCompanyWithoutMembershipAsync(IServiceProvider services, int companyId, bool companyActive)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        db.Companies.Add(new Company
        {
            Id = companyId,
            Name = $"Company {companyId}",
            Code = $"C{companyId}",
            IsActive = companyActive
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task SuperAdmin_CanSelectActiveCompanyWithoutMembership()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyWithoutMembershipAsync(services, 17, companyActive: true);
        var context = CreateAuthenticatedContext(services, "17", isSuperAdmin: true);
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal("17", context.User.FindFirst("company_id")?.Value);
        Assert.Equal("Company 17", context.User.FindFirst("company_name")?.Value);
    }

    [Fact]
    public async Task SuperAdmin_CannotSelectInactiveCompanyWithoutMembership()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        await SeedCompanyWithoutMembershipAsync(services, 17, companyActive: false);
        var context = CreateAuthenticatedContext(services, "17", isSuperAdmin: true);
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal("/Companies/Select", context.Response.Headers.Location.ToString());
        Assert.Null(context.User.FindFirst("company_id"));
        Assert.Null(context.User.FindFirst("company_name"));
    }

}
