using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Setup;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InitialSetupTests
{
    private const string SetupTokenValue = "initial-setup-token-with-32-bytes-minimum";

    private sealed class TestCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static ServiceProvider BuildServices(string databaseName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICompanyScope, TestCompanyScope>();
        services.AddDbContext<PortalDbContext>(options =>
            options.UseInMemoryDatabase(databaseName)
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<PortalUser>(options =>
        {
            options.Password.RequiredLength = 10;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<PortalDbContext>();
        return services.BuildServiceProvider();
    }

    private static InitialModel CreatePageModel(IServiceProvider services, bool enabled = true)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bootstrap:EnableInitialSetup"] = enabled.ToString(),
            ["Bootstrap:SetupToken"] = SetupTokenValue
        }).Build();

        var model = new InitialModel(
            services.GetRequiredService<PortalDbContext>(),
            services.GetRequiredService<UserManager<PortalUser>>(),
            services.GetRequiredService<RoleManager<IdentityRole>>(),
            configuration);

        var httpContext = new DefaultHttpContext();
        model.PageContext = new PageContext(new ActionContext(httpContext, new Microsoft.AspNetCore.Routing.RouteData(), new PageActionDescriptor()));
        model.TempData = new TempDataDictionary(httpContext, new TestTempDataProvider());
        return model;
    }

    [Fact]
    public async Task InitialSetup_CreatesFirstCompanyAndGlobalSuperAdmin_ThenClosesSetup()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"));
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var model = CreatePageModel(scope.ServiceProvider);

        model.SetupToken = SetupTokenValue;
        model.CompanyName = "نمونه سازمان";
        model.CompanyCode = "SAMPLE-01";
        model.AdminDisplayName = "مدیر اولیه";
        model.AdminEmail = "admin@example.test";
        model.AdminPassword = "VeryStrong!Pass123";
        model.ConfirmPassword = model.AdminPassword;

        var result = await model.OnPostAsync(CancellationToken.None);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Account/Login", redirect.PageName);

        var company = await db.Companies.SingleAsync();
        var admin = await db.Users.SingleAsync();
        // Bootstrap runs before a company context exists; bypass the fail-closed tenant filter only in this assertion.
        var membership = await db.CompanyMemberships.IgnoreQueryFilters().SingleAsync();

        Assert.Equal("نمونه سازمان", company.Name);
        Assert.Equal("SAMPLE-01", company.Code);
        Assert.Equal(admin.Id, membership.UserId);
        Assert.Equal(company.Id, membership.CompanyId);
        Assert.Equal("CompanyAdmin", membership.Role);
        Assert.True(membership.IsActive);
        Assert.False(admin.EmailConfirmed);
        Assert.True(await scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>()
            .IsInRoleAsync(admin, "SuperAdmin"));

        var secondAttempt = CreatePageModel(scope.ServiceProvider);
        Assert.IsType<NotFoundResult>(await secondAttempt.OnGetAsync());
    }

    [Fact]
    public async Task InitialSetup_RejectsWrongTokenWithoutCreatingAnyRecords()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"));
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var model = CreatePageModel(scope.ServiceProvider);

        model.SetupToken = "wrong-token";
        model.CompanyName = "نمونه سازمان";
        model.CompanyCode = "SAMPLE-01";
        model.AdminDisplayName = "مدیر اولیه";
        model.AdminEmail = "admin@example.test";
        model.AdminPassword = "VeryStrong!Pass123";
        model.ConfirmPassword = model.AdminPassword;

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.False(model.ModelState.IsValid);
        Assert.Empty(await db.Companies.ToListAsync());
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task InitialSetup_IsUnavailableWhenDisabled()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"));
        await using var scope = provider.CreateAsyncScope();
        var model = CreatePageModel(scope.ServiceProvider, enabled: false);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync());
    }
}
