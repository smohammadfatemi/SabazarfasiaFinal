using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Caching.Memory;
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
builder.Services.AddHttpClient<TadbirSalesBridgeClient>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<TadbirFinanceReadService>();
builder.Services.AddScoped<FinanceJournalPostingService>();
builder.Services.AddScoped<UmiMomEconomicEvaluationService>();
builder.Services.AddScoped<UmiMomProjectFeasibilityService>();
builder.Services.AddScoped<UmiMomInvestmentCaseCalculator>();
builder.Services.AddScoped<UmiMomCashFlowService>();
builder.Services.AddScoped<UmiMomDemandForecastService>();
builder.Services.AddHostedService<SuggestionSlaReminderHostedService>();
builder.Services.AddHostedService<ActivityLogArchiveService>();
builder.Services.AddSingleton<PortalBackupScheduleHostedService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<PortalBackupScheduleHostedService>());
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
builder.Services.AddHttpClient("PortalWidgets", client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<IssabelCdrCsvParser>();
builder.Services.AddScoped<IssabelCdrPreviewStore>();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<IssabelIntegrationOptions>, IssabelIntegrationOptionsValidator>();
builder.Services.AddScoped<IssabelAmiConnectionService>();
builder.Services.AddOptions<IssabelIntegrationOptions>()
    .Bind(builder.Configuration.GetSection(IssabelIntegrationOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddHostedService<DailyQuoteSeedHostedService>();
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
app.UseMiddleware<SabaWorkPortal.Services.CloudflareClientIpMiddleware>();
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
app.MapGet("/api/widgets/weather", async (string province, IHttpClientFactory factory, Microsoft.Extensions.Caching.Memory.IMemoryCache cache, CancellationToken ct) =>
{
    var locations = new Dictionary<string, (double Lat, double Lon)>(StringComparer.OrdinalIgnoreCase)
    {
        ["tehran"]=(35.6892,51.3890),["alborz"]=(35.8400,50.9391),["isfahan"]=(32.6546,51.6680),
        ["fars"]=(29.5918,52.5837),["razavi-khorasan"]=(36.2972,59.6067),["east-azerbaijan"]=(38.0962,46.2738),
        ["west-azerbaijan"]=(37.5527,45.0761),["ardabil"]=(38.2498,48.2933),["bushehr"]=(28.9234,50.8203),
        ["chaharmahal"]=(32.3256,50.8644),["south-khorasan"]=(32.8663,59.2211),["north-khorasan"]=(37.4747,57.3290),
        ["khuzestan"]=(31.3183,48.6706),["zanjan"]=(36.6736,48.4787),["semnan"]=(35.5769,53.3950),
        ["sistan"]=(29.4963,60.8629),["qazvin"]=(36.2688,50.0041),["qom"]=(34.6416,50.8746),
        ["kurdistan"]=(35.3149,46.9988),["kerman"]=(30.2839,57.0834),["kermanshah"]=(34.3142,47.0650),
        ["kohgiluyeh"]=(30.6682,51.5880),["golestan"]=(36.8390,54.4342),["gilan"]=(37.2808,49.5832),
        ["lorestan"]=(33.4878,48.3558),["mazandaran"]=(36.5659,53.0586),["markazi"]=(34.0954,49.7013),
        ["hormozgan"]=(27.1865,56.2808),["hamadan"]=(34.7992,48.5146),["yazd"]=(31.8974,54.3569),["ilam"]=(33.6374,46.4227)
    };
    if (!locations.TryGetValue(province ?? "", out var point)) return Results.BadRequest(new { error = "invalid_province" });
    var key = "portal-weather-" + province.ToLowerInvariant();
    if (!cache.TryGetValue<string>(key, out var json))
    {
        var url = $"https://api.open-meteo.com/v1/forecast?latitude={point.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={point.Lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&forecast_days=4&timezone=Asia%2FTehran&temperature_unit=celsius&wind_speed_unit=kmh";
        try { json = await factory.CreateClient("PortalWidgets").GetStringAsync(url, ct); cache.Set(key, json, TimeSpan.FromMinutes(10)); }
        catch { return Results.Problem("Weather provider is temporarily unavailable.", statusCode: 503); }
    }
    return Results.Content(json!, "application/json");
}).AllowAnonymous().RequireRateLimiting("PortalRequests");

app.MapGet("/api/widgets/daily-quote", async (PortalDbContext db, CancellationToken ct) =>
{
    TimeZoneInfo tehran;
    try { tehran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"); }
    catch (TimeZoneNotFoundException) { tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran"); }
    var tehranDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tehran));
    var count = await db.DailyQuotes.AsNoTracking().CountAsync(x => x.IsActive, ct);
    if (count == 0) return Results.Problem("Daily quote library is being prepared.", statusCode: 503);
    var offset = DailyQuoteSelection.GetOffset(tehranDate, count);
    var quote = await db.DailyQuotes.AsNoTracking()
        .Where(x => x.IsActive)
        .OrderBy(x => x.Id)
        .Skip(offset)
        .Select(x => new { x.Text, x.Author, x.SourceName, x.SourceUrl, x.Language })
        .FirstOrDefaultAsync(ct);
    if (quote is null) return Results.Problem("Daily quote is unavailable.", statusCode: 503);
    return Results.Ok(new { date = tehranDate.ToString("yyyy-MM-dd"), quote.Text, quote.Author, source = quote.SourceName, sourceUrl = quote.SourceUrl, quote.Language, total = count });
}).AllowAnonymous().RequireRateLimiting("PortalRequests");
app.MapGet("/api/widgets/exchange-rates", async (IHttpClientFactory factory, Microsoft.Extensions.Caching.Memory.IMemoryCache cache, CancellationToken ct) =>
{
    const string key = "portal-exchange-rates";
    if (!cache.TryGetValue<string>(key, out var json))
    {
        try { json = await factory.CreateClient("PortalWidgets").GetStringAsync("https://nerkhara.com/api/v1/latest.json", ct); cache.Set(key, json, TimeSpan.FromMinutes(2)); }
        catch { return Results.Problem("Exchange-rate provider is temporarily unavailable.", statusCode: 503); }
    }
    return Results.Content(json!, "application/json");
}).AllowAnonymous().RequireRateLimiting("PortalRequests");
app.MapRazorPages().RequireRateLimiting("PortalRequests");

app.Run();