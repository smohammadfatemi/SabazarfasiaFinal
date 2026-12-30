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
    private sealed class EmptyCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }

    private static ServiceProvider CreateServices(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<PortalDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<ICompanyScope, EmptyCompanyScope>();
        return services.BuildServiceProvider();
    }

    private static DefaultHttpContext CreateAuthenticatedContext(IServiceProvider services, string cookieValue)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, "user-1"),
                    new Claim("company_id", "999"),
                    new Claim("company_name", "Stale company")
                ],
                authenticationType: "Test"))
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
    [Fact]
    public async Task SuperAdmin_CanOpenCompanyOnboardingWithoutSelectingTenant()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, "global-admin"),
                    new Claim(ClaimTypes.Role, "SuperAdmin")
                ],
                authenticationType: "Test"))
        };
        context.Request.Path = "/SuperAdmin/Companies";
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Null(context.User.FindFirst("company_id"));
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task RegularUser_CannotBypassTenantSelectionForCompanyOnboarding()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "employee-1")],
                authenticationType: "Test"))
        };
        context.Request.Path = "/SuperAdmin/Companies";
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
    }


    [Fact]
    public async Task AuthenticatedWithoutCompany_ConnectedBootstrapHealthIsAllowed()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = CreateAuthenticatedContext(services, string.Empty);
        context.Request.Path = "/api/umi-mom/health";
        context.Request.Method = HttpMethods.Get;
        context.Request.Headers["X-UMI-Data-Mode"] = "connected";
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Null(context.Response.Headers["X-Portal-Company-Required"].FirstOrDefault());
    }

    [Fact]
    public async Task AuthenticatedWithoutCompany_ConnectedProtectedApiReturnsExplicitCompanyRequired()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = CreateAuthenticatedContext(services, string.Empty);
        context.Request.Path = "/api/umi-mom/projects";
        context.Request.Headers["X-UMI-Data-Mode"] = "connected";
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal("true", context.Response.Headers["X-Portal-Company-Required"].ToString());
    }

    [Fact]
    public async Task AuthenticatedWithoutCompany_IndependentUmiMomApiRemainsAvailable()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = CreateAuthenticatedContext(services, string.Empty);
        context.Request.Path = "/api/umi-mom/projects";
        context.Request.Headers["X-UMI-Data-Mode"] = "independent";
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Null(context.Response.Headers["X-Portal-Company-Required"].FirstOrDefault());
    }

    [Fact]
    public async Task AuthenticatedWithoutCompany_CsrfBootstrapIsAllowed()
    {
        await using var services = CreateServices(Guid.NewGuid().ToString("N"));
        var context = CreateAuthenticatedContext(services, string.Empty);
        context.Request.Path = "/api/auth/csrf";
        context.Request.Method = HttpMethods.Get;
        context.Request.Headers["X-UMI-Data-Mode"] = "connected";
        var nextCalled = false;
        var middleware = new CompanyContextMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

}
