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

DataProtectionSetup.Configure(builder.Services, builder.Configuration, builder.Environment);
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
builder.Services.AddScoped<MenuPermissionService>();
builder.Services.AddScoped<CompanyIntegrationSecretProtector>();
builder.Services.AddScoped<CompanyIntegrationConnectionTester>();
builder.Services.AddScoped<ExternalFinanceSourceReader>();
builder.Services.AddScoped<Emergency503PagePublisher>();
builder.Services.AddScoped<FinanceJournalPostingService>();
builder.Services.AddHostedService<SuggestionSlaReminderHostedService>();
builder.Services.AddHostedService<ActivityLogArchiveService>();
builder.Services.AddHostedService<Emergency503PageRefreshService>();
builder.Services.AddHostedService<ExternalFinanceSourcePollingService>();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<IPPanelSmsOptions>, IPPanelSmsOptionsValidator>();
builder.Services.AddOptions<IPPanelSmsOptions>()
    .Bind(builder.Configuration.GetSection(IPPanelSmsOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddHttpClient<IPPanelSmsSender>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddTransient<ISmsSender>(services => services.GetRequiredService<IPPanelSmsSender>());
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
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

    foreach (var roleName in new[] { "SuperAdmin", "CompanyAdmin", "HRManager", "Employee", "Technician" })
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
app.UseRequestLocalization(new RequestLocalizationOptions { DefaultRequestCulture = new RequestCulture(fa), SupportedCultures = [fa, new CultureInfo("en-US")], SupportedUICultures = [fa, new CultureInfo("en-US")] });
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Error"); app.UseHsts(); }
app.UseHttpsRedirection();
app.UseMiddleware<SabaWorkPortal.Services.SecurityHeadersMiddleware>();
app.UseStaticFiles();
Directory.CreateDirectory(PortalPersistentStorage.ProfilePhotos);
Directory.CreateDirectory(PortalPersistentStorage.MessageFiles);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(PortalPersistentStorage.ProfilePhotos),
    RequestPath = "/uploads/profiles"
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<SabaWorkPortal.Services.CompanyContextMiddleware>();
app.UseMiddleware<MenuAuthorizationMiddleware>();
app.UseAuthorization();
app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous()
    .RequireRateLimiting("PortalRequests");

app.MapGet("/health/ready", async (PortalDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        if (await db.Database.CanConnectAsync(cancellationToken))
        {
            var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
            if (!pendingMigrations.Any())
                return Results.Ok(new { status = "ready" });
        }
    }
    catch
    {
        // Keep readiness responses generic; do not disclose connection details.
    }

    return Results.Json(new { status = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
})
.AllowAnonymous()
.RequireRateLimiting("PortalRequests");

app.MapGet("/culture/{culture}", (string culture, HttpContext context) =>
{
    if (culture is not ("fa-IR" or "en-US")) return Results.BadRequest();
    var cookie = CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture));
    context.Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName, cookie, new CookieOptions
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true,
        Secure = true, SameSite = SameSiteMode.Lax
    });
    var returnUrl = context.Request.Query["returnUrl"].ToString();
    if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith("/", StringComparison.Ordinal) ||
        returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal))
        returnUrl = "/";
    return Results.LocalRedirect(returnUrl);
}).AllowAnonymous();
app.MapRazorPages().RequireRateLimiting("PortalRequests");

app.Run();