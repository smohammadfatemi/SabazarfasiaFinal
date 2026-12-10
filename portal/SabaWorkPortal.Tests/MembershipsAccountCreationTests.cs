using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Admin;
using SabaWorkPortal.Pages.Account;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MembershipsAccountCreationTests
{
    private sealed class TestCompanyScope(int companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static ServiceProvider BuildServices(string databaseName, int companyId)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<ICompanyScope>(new TestCompanyScope(companyId));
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
        .AddEntityFrameworkStores<PortalDbContext>()
        .AddDefaultTokenProviders();
        return services.BuildServiceProvider();
    }

    private static void ConfigurePageContext(PageModel model, string userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId)],
            authenticationType: "test"));
        model.PageContext = new PageContext(new ActionContext(
            httpContext,
            new Microsoft.AspNetCore.Routing.RouteData(),
            new PageActionDescriptor()));
    }

    private static async Task<(PortalUser Admin, int CompanyId)> SeedCompanyAdminAsync(
        PortalDbContext db, UserManager<PortalUser> users)
    {
        var company = new Company { Name = "شرکت آزمون", Code = "TEST-01", IsActive = true };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var admin = new PortalUser
        {
            UserName = "owner@example.test",
            Email = "owner@example.test",
            DisplayName = "مدیر شرکت"
        };
        var created = await users.CreateAsync(admin, "Owner!StrongPass123");
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(x => x.Description)));

        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = admin.Id,
            CompanyId = company.Id,
            Role = "CompanyAdmin",
            IsActive = true
        });
        await db.SaveChangesAsync();
        return (admin, company.Id);
    }

    [Fact]
    public async Task CompanyAdmin_CanCreateManualUserAndMembershipInOwnCompany()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var model = new MembershipsModel(db, users, scope.ServiceProvider.GetRequiredService<ICompanyScope>(), new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PublicBaseUrl"] = "https://portal.example.test" }).Build());
        ConfigurePageContext(model, admin.Id);
        model.NewUserDisplayName = "کارمند جدید";
        model.NewUserEmail = "employee@example.test";
        model.NewUserPassword = "Employee!Strong123";
        model.NewUserRole = "Employee";

        var result = await model.OnPostCreateAccountAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        var employee = await users.FindByEmailAsync("employee@example.test");
        Assert.NotNull(employee);
        Assert.Equal("کارمند جدید", employee.DisplayName);

        var membership = await db.CompanyMemberships.SingleAsync(x => x.UserId == employee.Id);
        Assert.Equal(companyId, membership.CompanyId);
        Assert.Equal("Employee", membership.Role);
        Assert.True(membership.IsActive);
        Assert.Contains(await db.ActivityLogs.ToListAsync(), x =>
            x.ActionKey == "company.member.account_created" && x.EntityId == employee.Id);
    }


    [Fact]
    public async Task CompanyAdmin_CanIssueOneTimeResetLinkForActiveMember()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var employee = new PortalUser
        {
            UserName = "reset-target@example.test",
            Email = "reset-target@example.test",
            DisplayName = "کاربر بازیابی"
        };
        var created = await users.CreateAsync(employee, "Employee!StrongPass123");
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(x => x.Description)));
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = employee.Id,
            CompanyId = companyId,
            Role = "Employee",
            IsActive = true
        });
        await db.SaveChangesAsync();

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PublicBaseUrl"] = "https://portal.example.test"
        }).Build();
        var model = new MembershipsModel(db, users, scope.ServiceProvider.GetRequiredService<ICompanyScope>(), configuration);
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostGeneratePasswordResetLinkAsync(employee.Id, CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.NotNull(model.OneTimePasswordResetUrl);
        var resetUri = new Uri(model.OneTimePasswordResetUrl);
        Assert.Equal("https", resetUri.Scheme);
        Assert.Equal("portal.example.test", resetUri.Host);

        var query = QueryHelpers.ParseQuery(resetUri.Query);
        var resetPage = new ResetPasswordModel(users);
        ConfigurePageContext(resetPage, employee.Id);
        Assert.IsType<PageResult>(resetPage.OnGet(query["user"].ToString(), query["token"].ToString()));

        resetPage.Password = "Changed!StrongPass123";
        resetPage.ConfirmPassword = resetPage.Password;
        Assert.IsType<RedirectToPageResult>(await resetPage.OnPostAsync());
        Assert.True(await users.CheckPasswordAsync(employee, "Changed!StrongPass123"));

        var audit = await db.ActivityLogs.SingleAsync(x => x.ActionKey == "account.password_reset_link.issued");
        Assert.Equal(employee.Id, audit.EntityId);
        Assert.DoesNotContain("token", audit.Description, StringComparison.OrdinalIgnoreCase);
    }


    [Fact]
    public async Task CompanyAdmin_CannotIssueResetLinkForAnotherCompanyAdmin()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var peerAdmin = new PortalUser
        {
            UserName = "peer-admin@example.test",
            Email = "peer-admin@example.test",
            DisplayName = "مدیر همکار"
        };
        var created = await users.CreateAsync(peerAdmin, "PeerAdmin!Strong123");
        Assert.True(created.Succeeded);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = peerAdmin.Id,
            CompanyId = companyId,
            Role = "CompanyAdmin",
            IsActive = true
        });
        await db.SaveChangesAsync();

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PublicBaseUrl"] = "https://portal.example.test"
        }).Build();
        var model = new MembershipsModel(db, users, scope.ServiceProvider.GetRequiredService<ICompanyScope>(), configuration);
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostGeneratePasswordResetLinkAsync(peerAdmin.Id, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Null(model.OneTimePasswordResetUrl);
        Assert.Empty(await db.ActivityLogs.Where(x => x.ActionKey == "account.password_reset_link.issued").ToListAsync());
    }

    [Fact]
    public async Task CompanyAdmin_CannotCreateGlobalSuperAdminThroughMembershipForm()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, _) = await SeedCompanyAdminAsync(db, users);

        var model = new MembershipsModel(db, users, scope.ServiceProvider.GetRequiredService<ICompanyScope>(), new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PublicBaseUrl"] = "https://portal.example.test" }).Build());
        ConfigurePageContext(model, admin.Id);
        model.NewUserDisplayName = "کاربر غیرمجاز";
        model.NewUserEmail = "forbidden@example.test";
        model.NewUserPassword = "Employee!Strong123";
        model.NewUserRole = "SuperAdmin";

        var result = await model.OnPostCreateAccountAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.False(model.ModelState.IsValid);
        Assert.Null(await users.FindByEmailAsync("forbidden@example.test"));
        Assert.Empty(await db.CompanyMemberships.Where(x => x.UserId != admin.Id).ToListAsync());
    }

    [Fact]
    public async Task CompanyAdmin_RoleChangeIsRecordedInCompanyActivityLog()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var employee = new PortalUser
        {
            UserName = "role-target@example.test",
            Email = "role-target@example.test",
            DisplayName = "کاربر تغییر نقش"
        };
        Assert.True((await users.CreateAsync(employee, "Employee!StrongPass123")).Succeeded);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = employee.Id,
            CompanyId = companyId,
            Role = "Employee",
            IsActive = true
        });
        await db.SaveChangesAsync();

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostAsync(employee.Email!, "Technician");

        Assert.IsType<PageResult>(result);
        var membership = await db.CompanyMemberships.SingleAsync(x => x.UserId == employee.Id);
        Assert.Equal("Technician", membership.Role);
        var audit = await db.ActivityLogs.SingleAsync(x => x.ActionKey == "company.member.membership_updated");
        Assert.Equal(companyId, audit.CompanyId);
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal(employee.Id, audit.EntityId);
        Assert.Contains("Employee", audit.Description);
        Assert.Contains("Technician", audit.Description);
    }

    [Fact]
    public async Task CompanyAdmin_DeactivationIsRecordedInCompanyActivityLog()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var employee = new PortalUser
        {
            UserName = "deactivate-target@example.test",
            Email = "deactivate-target@example.test",
            DisplayName = "کاربر غیرفعال‌شونده"
        };
        Assert.True((await users.CreateAsync(employee, "Employee!StrongPass123")).Succeeded);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = employee.Id,
            CompanyId = companyId,
            Role = "Employee",
            IsActive = true
        });
        await db.SaveChangesAsync();

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostDeactivateAsync(employee.Id);

        Assert.IsType<PageResult>(result);
        Assert.False((await db.CompanyMemberships.SingleAsync(x => x.UserId == employee.Id)).IsActive);
        var audit = await db.ActivityLogs.SingleAsync(x => x.ActionKey == "company.member.deactivated");
        Assert.Equal(companyId, audit.CompanyId);
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal(employee.Id, audit.EntityId);
        Assert.Contains("Employee", audit.Description);
    }

    [Fact]
    public async Task CompanyAdmin_CannotDeactivateMembershipFromAnotherCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using var provider = BuildServices(databaseName, 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);
        var otherCompany = new Company { Name = "شرکت دوم", Code = "TEST-02", IsActive = true };
        db.Companies.Add(otherCompany);
        await db.SaveChangesAsync();

        var employee = new PortalUser
        {
            UserName = "other-company-member@example.test",
            Email = "other-company-member@example.test",
            DisplayName = "عضو شرکت دوم"
        };
        Assert.True((await users.CreateAsync(employee, "Employee!StrongPass123")).Succeeded);
        await using (var otherProvider = BuildServices(databaseName, otherCompany.Id))
        await using (var otherScope = otherProvider.CreateAsyncScope())
        {
            var otherDb = otherScope.ServiceProvider.GetRequiredService<PortalDbContext>();
            otherDb.CompanyMemberships.Add(new UserCompanyMembership
            {
                UserId = employee.Id,
                CompanyId = otherCompany.Id,
                Role = "Employee",
                IsActive = true
            });
            await otherDb.SaveChangesAsync();
        }

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostDeactivateAsync(employee.Id);

        Assert.IsType<PageResult>(result);
        Assert.True((await db.CompanyMemberships.IgnoreQueryFilters().SingleAsync(x =>
            x.UserId == employee.Id && x.CompanyId == otherCompany.Id)).IsActive);
        Assert.Empty(await db.ActivityLogs.Where(x => x.ActionKey == "company.member.deactivated").ToListAsync());
        Assert.Equal(companyId, scope.ServiceProvider.GetRequiredService<ICompanyScope>().CompanyId);
    }

    [Fact]
    public async Task CompanyAdmin_AddingExistingOtherCompanyUser_CreatesOnlyCurrentCompanyMembership()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using var provider = BuildServices(databaseName, 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);
        var otherCompany = new Company { Name = "شرکت دوم", Code = "TEST-02", IsActive = true };
        db.Companies.Add(otherCompany);
        await db.SaveChangesAsync();

        var employee = new PortalUser
        {
            UserName = "shared-member@example.test",
            Email = "shared-member@example.test",
            DisplayName = "عضو مشترک"
        };
        Assert.True((await users.CreateAsync(employee, "Employee!StrongPass123")).Succeeded);
        await using (var otherProvider = BuildServices(databaseName, otherCompany.Id))
        await using (var otherScope = otherProvider.CreateAsyncScope())
        {
            var otherDb = otherScope.ServiceProvider.GetRequiredService<PortalDbContext>();
            otherDb.CompanyMemberships.Add(new UserCompanyMembership
            {
                UserId = employee.Id,
                CompanyId = otherCompany.Id,
                Role = "Technician",
                IsActive = true
            });
            await otherDb.SaveChangesAsync();
        }

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostAsync(employee.Email!, "Employee");

        Assert.IsType<PageResult>(result);
        var memberships = await db.CompanyMemberships.IgnoreQueryFilters().Where(x => x.UserId == employee.Id)
            .OrderBy(x => x.CompanyId).ToListAsync();
        Assert.Equal(2, memberships.Count);
        Assert.Equal("Employee", memberships.Single(x => x.CompanyId == companyId).Role);
        Assert.Equal("Technician", memberships.Single(x => x.CompanyId == otherCompany.Id).Role);
        Assert.True(memberships.All(x => x.IsActive));
        Assert.Contains(await db.ActivityLogs.ToListAsync(), x =>
            x.CompanyId == companyId && x.EntityId == employee.Id
            && x.ActionKey == "company.member.membership_created");
    }

    [Fact]
    public async Task CompanyAdmin_CanReactivateOrdinaryMemberAndAuditIt()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var employee = new PortalUser
        {
            UserName = "reactivate-target@example.test",
            Email = "reactivate-target@example.test",
            DisplayName = "کاربر فعال‌شونده"
        };
        Assert.True((await users.CreateAsync(employee, "Employee!StrongPass123")).Succeeded);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = employee.Id,
            CompanyId = companyId,
            Role = "Employee",
            IsActive = false
        });
        await db.SaveChangesAsync();

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostActivateAsync(employee.Id);

        Assert.IsType<PageResult>(result);
        Assert.True((await db.CompanyMemberships.SingleAsync(x => x.UserId == employee.Id)).IsActive);
        var audit = await db.ActivityLogs.SingleAsync(x => x.ActionKey == "company.member.activated");
        Assert.Equal(companyId, audit.CompanyId);
        Assert.Equal(admin.Id, audit.UserId);
        Assert.Equal(employee.Id, audit.EntityId);
    }

    [Fact]
    public async Task CompanyAdmin_CannotReactivateAnotherCompanyAdmin()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var (admin, companyId) = await SeedCompanyAdminAsync(db, users);

        var peerAdmin = new PortalUser
        {
            UserName = "inactive-peer-admin@example.test",
            Email = "inactive-peer-admin@example.test",
            DisplayName = "مدیر غیرفعال"
        };
        Assert.True((await users.CreateAsync(peerAdmin, "PeerAdmin!Strong123")).Succeeded);
        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = peerAdmin.Id,
            CompanyId = companyId,
            Role = "CompanyAdmin",
            IsActive = false
        });
        await db.SaveChangesAsync();

        var model = new MembershipsModel(db, users,
            scope.ServiceProvider.GetRequiredService<ICompanyScope>(),
            new ConfigurationBuilder().Build());
        ConfigurePageContext(model, admin.Id);

        var result = await model.OnPostActivateAsync(peerAdmin.Id);

        Assert.IsType<ForbidResult>(result);
        Assert.False((await db.CompanyMemberships.SingleAsync(x => x.UserId == peerAdmin.Id)).IsActive);
        Assert.Empty(await db.ActivityLogs.Where(x => x.ActionKey == "company.member.activated").ToListAsync());
    }
}
