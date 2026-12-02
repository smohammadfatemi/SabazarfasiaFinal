using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

var builder = WebApplication.CreateBuilder(args);

// In production, persist the ASP.NET Core key ring outside the publish/web root.
// Losing this key ring invalidates authentication cookies and outstanding Identity tokens.
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Data Protection key storage is not configured. Set DataProtection__KeysPath to a persistent, access-controlled directory outside the application web root.");
    }
}
else
{
    var fullKeysPath = Path.GetFullPath(dataProtectionKeysPath);
    var webRootPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));
    var webRootPrefix = Path.EndsInDirectorySeparator(webRootPath)
        ? webRootPath
        : webRootPath + Path.DirectorySeparatorChar;
    if (fullKeysPath.Equals(webRootPath, StringComparison.OrdinalIgnoreCase)
        || fullKeysPath.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Data Protection keys must be stored outside the web root.");
    }

    Directory.CreateDirectory(fullKeysPath);
    builder.Services.AddDataProtection()
        .SetApplicationName(builder.Configuration["DataProtection:ApplicationName"] ?? "SabaWorkPortal")
        .PersistKeysToFileSystem(new DirectoryInfo(fullKeysPath));
}
var portalConnectionString = builder.Configuration.GetConnectionString("Portal");
if (string.IsNullOrWhiteSpace(portalConnectionString))
{
    throw new InvalidOperationException(
        "Portal database is not configured. Set ConnectionStrings__Portal in the deployment environment or secret store.");
}
builder.Services.AddLocalization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("PortalRequests", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("AccountLogin", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("AccountRecovery", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("RequestCreation", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("InitialSetup", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<SabaWorkPortal.Services.ICompanyScope, SabaWorkPortal.Services.CompanyScope>();
builder.Services.AddScoped<ISmsSender, LoggingSmsSender>();
builder.Services.Configure<ActiveDirectoryOptions>(builder.Configuration.GetSection("ActiveDirectory"));
builder.Services.AddScoped<IActiveDirectoryAuthenticator, ActiveDirectoryAuthenticator>();
builder.Services.AddRazorPages();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IssabelCdrCsvParser>();
builder.Services.AddScoped<IssabelCdrPreviewStore>();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<IssabelIntegrationOptions>, IssabelIntegrationOptionsValidator>();
builder.Services.AddScoped<IssabelAmiConnectionService>();
builder.Services.AddOptions<IssabelIntegrationOptions>()
    .Bind(builder.Configuration.GetSection(IssabelIntegrationOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddDbContext<PortalDbContext>(options =>
    options.UseSqlServer(portalConnectionString));
builder.Services.AddIdentity<PortalUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    // Avoid duplicate email identities, which complicate account recovery and SMS verification.
    options.User.RequireUniqueEmail = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<PortalDbContext>()
.AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Name = builder.Configuration["Portal:CookieName"] ?? "WorkPortal.Auth";
});
var app = builder.Build();

// Optional, explicit bootstrap: never create a default password or auto-promote a random user.
// Enable only after applying database migrations and provisioning the intended account.
if (app.Configuration.GetValue<bool>("Bootstrap:EnableSuperAdmin"))
{
    var adminEmail = app.Configuration["Bootstrap:SuperAdminEmail"]?.Trim();
    if (string.IsNullOrWhiteSpace(adminEmail))
        throw new InvalidOperationException("Bootstrap is enabled but Bootstrap:SuperAdminEmail is not configured.");

    await using var bootstrapScope = app.Services.CreateAsyncScope();
    var roleManager = bootstrapScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = bootstrapScope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();

    foreach (var roleName in new[] { "SuperAdmin", "CompanyAdmin", "Employee", "Technician" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var createRole = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!createRole.Succeeded)
                throw new InvalidOperationException($"Role bootstrap failed for {roleName}: " + string.Join("; ", createRole.Errors.Select(e => e.Code)));
        }
    }

    var bootstrapUser = await userManager.FindByEmailAsync(adminEmail);
    if (bootstrapUser is null)
        throw new InvalidOperationException("Configured SuperAdmin account was not found. Create and verify the account first.");

    if (!bootstrapUser.EmailConfirmed)
        throw new InvalidOperationException("Configured SuperAdmin account email must be confirmed before bootstrap.");

    if (!await userManager.IsInRoleAsync(bootstrapUser, "SuperAdmin"))
    {
        var grant = await userManager.AddToRoleAsync(bootstrapUser, "SuperAdmin");
        if (!grant.Succeeded)
            throw new InvalidOperationException("SuperAdmin role assignment failed: " + string.Join("; ", grant.Errors.Select(e => e.Code)));
    }
}

var fa = new CultureInfo("fa-IR");
CultureInfo.DefaultThreadCurrentCulture = fa;
CultureInfo.DefaultThreadCurrentUICulture = fa;
app.UseRequestLocalization(new RequestLocalizationOptions { DefaultRequestCulture = new RequestCulture(fa), SupportedCultures = [fa], SupportedUICultures = [fa] });
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Error"); app.UseHsts(); }
app.UseHttpsRedirection();
app.UseMiddleware<SabaWorkPortal.Services.SecurityHeadersMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<SabaWorkPortal.Services.CompanyContextMiddleware>();
app.UseAuthorization();
app.MapRazorPages().RequireRateLimiting("PortalRequests");
app.Run();
