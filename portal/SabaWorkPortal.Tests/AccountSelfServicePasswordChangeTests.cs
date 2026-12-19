using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Account;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class AccountSelfServicePasswordChangeTests
{
    private sealed class TestCompanyScope(int companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static ServiceProvider BuildServices(string databaseName, int companyId)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme);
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
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<PortalDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();
        return services.BuildServiceProvider();
    }

    private static void ConfigurePageContext(PageModel model, string userId, ServiceProvider provider)
    {
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Name, "password-test-user")],
            authenticationType: "test"));
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;
        model.PageContext = new PageContext(new ActionContext(
            httpContext,
            new Microsoft.AspNetCore.Routing.RouteData(),
            new PageActionDescriptor()));
    }

    private static async Task<PortalUser> CreateMemberAsync(PortalDbContext db, UserManager<PortalUser> users, string? password)
    {
        var company = new Company { Name = "شرکت آزمون گذرواژه", Code = "PW-TEST", IsActive = true };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var user = new PortalUser
        {
            UserName = "password.user@example.test",
            Email = "password.user@example.test",
            EmailConfirmed = true,
            DisplayName = "کاربر آزمون"
        };
        var created = password is null
            ? await users.CreateAsync(user)
            : await users.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(x => x.Description)));

        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = user.Id,
            CompanyId = company.Id,
            Role = "Employee",
            IsActive = true
        });
        await db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task MemberCanChangeLocalPasswordAndReceivesCompanyScopedAuditEvent()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<PortalUser>>();
        const string oldPassword = "Old!StrongPass123";
        const string newPassword = "New!StrongPass456";
        var user = await CreateMemberAsync(db, users, oldPassword);

        var model = new ChangePasswordModel(users, signIn, db, NullLogger<ChangePasswordModel>.Instance);
        ConfigurePageContext(model, user.Id, provider);
        model.Input.CurrentPassword = oldPassword;
        model.Input.NewPassword = newPassword;
        model.Input.ConfirmPassword = newPassword;

        var result = await model.OnPostAsync(CancellationToken.None);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Account/ChangePassword", redirect.PageName);
        Assert.True(await users.CheckPasswordAsync(user, newPassword));
        Assert.False(await users.CheckPasswordAsync(user, oldPassword));
        var audit = await db.ActivityLogs.IgnoreQueryFilters()
            .SingleAsync(x => x.ActionKey == "security.password.self_change.succeeded");
        Assert.Equal(user.Id, audit.EntityId);
        Assert.Equal("PortalUser", audit.EntityType);
        Assert.Contains("ip=", audit.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WrongCurrentPasswordDoesNotChangePasswordAndIsAudited()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<PortalUser>>();
        const string oldPassword = "Old!StrongPass123";
        var user = await CreateMemberAsync(db, users, oldPassword);

        var model = new ChangePasswordModel(users, signIn, db, NullLogger<ChangePasswordModel>.Instance);
        ConfigurePageContext(model, user.Id, provider);
        model.Input.CurrentPassword = "Wrong!Password123";
        model.Input.NewPassword = "New!StrongPass456";
        model.Input.ConfirmPassword = model.Input.NewPassword;

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.True(model.ModelState.ContainsKey("Input.CurrentPassword"));
        Assert.True(await users.CheckPasswordAsync(user, oldPassword));
        Assert.False(await users.CheckPasswordAsync(user, "New!StrongPass456"));
        Assert.Single(await db.ActivityLogs.IgnoreQueryFilters()
            .Where(x => x.ActionKey == "security.password.self_change.failed").ToListAsync());
    }

    [Fact]
    public async Task AccountWithoutLocalPasswordCannotUsePortalPasswordChange()
    {
        await using var provider = BuildServices(Guid.NewGuid().ToString("N"), 1);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<PortalUser>>();
        var user = await CreateMemberAsync(db, users, password: null);

        var model = new ChangePasswordModel(users, signIn, db, NullLogger<ChangePasswordModel>.Instance);
        ConfigurePageContext(model, user.Id, provider);

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.False(model.HasLocalPassword);
        Assert.NotEmpty(model.ModelState);
    }

    [Fact]
    public void NewPasswordMustMeetMinimumLengthAndConfirmationMustMatch()
    {
        var shortPassword = new ChangePasswordModel.InputModel
        {
            CurrentPassword = "Old!StrongPass123",
            NewPassword = "Short1!",
            ConfirmPassword = "Short1!"
        };
        var errors = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(shortPassword, new ValidationContext(shortPassword), errors, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(ChangePasswordModel.InputModel.NewPassword)));

        var mismatch = new ChangePasswordModel.InputModel
        {
            CurrentPassword = "Old!StrongPass123",
            NewPassword = "New!StrongPass456",
            ConfirmPassword = "Different!Strong789"
        };
        errors.Clear();
        valid = Validator.TryValidateObject(mismatch, new ValidationContext(mismatch), errors, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(ChangePasswordModel.InputModel.ConfirmPassword)));
    }
}
