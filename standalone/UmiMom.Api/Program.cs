using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using System.Collections.Concurrent;
using System.Security.Claims;

var integratedMode = string.Equals(Environment.GetEnvironmentVariable("UMIMOM_MODE"), "PortalIntegrated", StringComparison.OrdinalIgnoreCase);
var migratedTenantDatabases = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
var tenantMigrationLocks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
var builder = WebApplication.CreateBuilder(args);
var secureCookiePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
var dataDirectory = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
if (string.IsNullOrWhiteSpace(dataDirectory)) dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
Directory.CreateDirectory(dataDirectory);
var dataProtectionKeysPath = Environment.GetEnvironmentVariable("UMIMOM_DATA_PROTECTION_KEYS");
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath))
    dataProtectionKeysPath = Path.Combine(dataDirectory, "dataprotection-keys");
dataProtectionKeysPath = Path.GetFullPath(dataProtectionKeysPath);
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("UMI-MOM")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
if (OperatingSystem.IsWindows())
    dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
var databasePath = Path.Combine(dataDirectory, "umi-mom.db");
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<UmiMomDbContext>((services, options) =>
{
    var selectedPath = databasePath;
    if (integratedMode)
    {
        var activeCompany = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.FindFirst("company_id")?.Value;
        if (!int.TryParse(activeCompany, out var companyId) || companyId <= 0)
            throw new InvalidOperationException("Verified Portal company context is required.");
        var request = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request;
        var requestedMode = request?.Headers["X-UMI-Data-Mode"].FirstOrDefault();
        var selectedMode = string.Equals(requestedMode, "independent", StringComparison.OrdinalIgnoreCase) ? "independent" : "connected";
        var tenantDirectory = Path.Combine(dataDirectory, "tenants", $"company-{companyId}");
        Directory.CreateDirectory(tenantDirectory);
        selectedPath = Path.Combine(tenantDirectory, $"{selectedMode}.db");
        var legacyPath = Path.Combine(dataDirectory, "tenants", $"company-{companyId}.db");
        if (selectedMode == "connected" && !File.Exists(selectedPath) && File.Exists(legacyPath))
            File.Copy(legacyPath, selectedPath, overwrite: false);
    }
    options.UseSqlite($"Data Source={selectedPath};Foreign Keys=True");
});
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 14;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
    options.User.RequireUniqueEmail = false;
}).AddEntityFrameworkStores<UmiMomDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "UMIMOM.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookiePolicy;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.HttpOnly = false;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookiePolicy;
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.ForwardLimit = 1;
});builder.Services.AddAuthorization();
builder.Services.AddScoped<InvestmentEvaluationService>();
builder.Services.AddScoped<OrderEconomicEvaluationService>();
builder.Services.AddScoped<MarketDemandForecastService>();
builder.Services.AddScoped<MarketOpportunityScoringService>();
builder.Services.AddScoped<SqlServerReadOnlyConnector>();
var optimizerUrl = Environment.GetEnvironmentVariable("UMIMOM_OPTIMIZER_URL") ?? "http://127.0.0.1:8001";
builder.Services.AddHttpClient<UmiMomOptimizerClient>(client => { client.BaseAddress = new Uri(optimizerUrl); client.Timeout = TimeSpan.FromSeconds(150); });
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
if (integratedMode)
{
    app.Use(async (context, next) =>
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is null || !IPAddress.IsLoopback(remote)) { context.Response.StatusCode = 403; return; }
        if (context.Request.Path.Equals("/api/umi-mom/health", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }
        var userId = context.Request.Headers["X-Portal-UserId"].FirstOrDefault();
        var userName = context.Request.Headers["X-Portal-UserName"].FirstOrDefault();
        var companyValue = context.Request.Headers["X-Portal-CompanyId"].FirstOrDefault();
        var roleValues = context.Request.Headers["X-Portal-Roles"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(userName)
            || !int.TryParse(companyValue, out var companyId) || companyId <= 0 || string.IsNullOrWhiteSpace(roleValues))
        { context.Response.StatusCode = 401; return; }
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier,userId), new(ClaimTypes.Name,userName),
            new("company_id",companyId.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        claims.AddRange(roleValues.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(role=>new Claim(ClaimTypes.Role,role)));
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims,"VerifiedPortalLoopback",ClaimTypes.Name,ClaimTypes.Role));
        var requestedDataMode = context.Request.Headers["X-UMI-Data-Mode"].FirstOrDefault();
        var selectedDataMode = string.Equals(requestedDataMode, "independent", StringComparison.OrdinalIgnoreCase) ? "independent" : "connected";
        var migrationKey = $"{companyId}:{selectedDataMode}";
        if (context.Request.Path.StartsWithSegments("/api/umi-mom")
            && !context.Request.Path.Equals("/api/umi-mom/health",StringComparison.OrdinalIgnoreCase)
            && !migratedTenantDatabases.ContainsKey(migrationKey))
        {
            var gate=tenantMigrationLocks.GetOrAdd(migrationKey,_=>new SemaphoreSlim(1,1));
            await gate.WaitAsync(context.RequestAborted);
            try
            {
                if(!migratedTenantDatabases.ContainsKey(migrationKey))
                {
                    var tenantDb=context.RequestServices.GetRequiredService<UmiMomDbContext>();
                    await tenantDb.Database.MigrateAsync(context.RequestAborted);
                    migratedTenantDatabases.TryAdd(migrationKey,0);
                }
            }
            finally { gate.Release(); }
        }
        await next();
    });
}
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api/umi-mom") && !path.Equals("/api/umi-mom/health", StringComparison.OrdinalIgnoreCase) &&
        !UmiMomAuthorizationPolicy.CanAccess(context.Request.Method, path, context.User))
    {
        context.Response.StatusCode = context.User.Identity?.IsAuthenticated == true ? StatusCodes.Status403Forbidden : StatusCodes.Status401Unauthorized;
        return;
    }
    var unsafeMethod = !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method) &&
        !HttpMethods.IsOptions(context.Request.Method);
    if (unsafeMethod && path.StartsWithSegments("/api"))
    {
        try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "antiforgery_validation_failed" });
            return;
        }
    }
    await next();
});
app.UseAuthorization();
app.MapGet("/api/umi-mom/health", (HttpContext context) => { var mode = string.Equals(context.Request.Headers["X-UMI-Data-Mode"].FirstOrDefault(), "independent", StringComparison.OrdinalIgnoreCase) ? "independent" : (integratedMode ? "connected" : "standalone"); return Results.Ok(new { status = "ok", product = "UMI-MOM", dataMode = mode, storageMode = integratedMode ? (mode == "independent" ? "portal-company-independent-sqlite" : "portal-company-connected-sqlite") : "standalone-sqlite", version = "0.1.0" }); });
app.MapPost("/api/umi-mom/organization-snapshot", async (
    System.Text.Json.JsonElement snapshot,
    UmiMomDbContext db,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var selectedMode = context.Request.Headers["X-UMI-Data-Mode"].FirstOrDefault();
    if (!integratedMode || !string.Equals(selectedMode, "connected", StringComparison.OrdinalIgnoreCase))
        return Results.Forbid();
    if (!int.TryParse(context.User.FindFirst("company_id")?.Value, out var companyId) ||
        !snapshot.TryGetProperty("companyId", out var snapshotCompany) ||
        !snapshotCompany.TryGetInt32(out var snapshotCompanyId) ||
        snapshotCompanyId != companyId ||
        !snapshot.TryGetProperty("source", out var source) ||
        !string.Equals(source.GetString(), "SabaWorkPortal", StringComparison.Ordinal))
        return Results.Forbid();

    try
    {
        var result = await UmiMomPortalSnapshotStore.StoreAsync(db, snapshot, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireAuthorization();
if (!integratedMode)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<UmiMomDbContext>();
    await db.Database.MigrateAsync();
    await UmiMomIdentityBootstrapper.SeedAsync(app.Services);
    app.MapUmiMomAuthentication();
}
else
{
    app.MapGet("/api/auth/csrf", (IAntiforgery antiforgery, HttpContext context) =>
    {
        var tokens=antiforgery.GetAndStoreTokens(context);
        return Results.Ok(new { requestToken=tokens.RequestToken });
    }).AllowAnonymous();
    app.MapGet("/api/auth/me", (HttpContext context) =>
    {
        if(context.User.Identity?.IsAuthenticated!=true)return Results.Unauthorized();
        var roles=context.User.FindAll(ClaimTypes.Role).Select(x=>x.Value).Distinct().ToArray();
        return Results.Ok(new { authenticated=true,userName=context.User.Identity.Name,name=context.User.Identity.Name,roles,companyId=context.User.FindFirst("company_id")?.Value,authMode="portal" });
    }).RequireAuthorization();
    app.MapPost("/api/auth/login",()=>Results.Problem("Authentication is managed by SabaWorkPortal.",statusCode:410)).AllowAnonymous();
    app.MapPost("/api/auth/logout",()=>Results.Problem("Sign out through SabaWorkPortal.",statusCode:410)).RequireAuthorization();
}

app.MapGet("/api/umi-mom/projects", async (UmiMomDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Projects.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
        .Select(x => new { x.Id, x.Code, x.Title, x.CurrencyCode, x.Version, x.HorizonPeriods, x.CreatedAtUtc }).ToListAsync(ct)));

app.MapGet("/api/umi-mom/projects/{projectId:guid}/scenarios", async (Guid projectId, UmiMomDbContext db, CancellationToken ct) =>
{
    if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
    return Results.Ok(await db.Scenarios.AsNoTracking().Where(x => x.ProjectId == projectId)
        .OrderBy(x => x.Code).Select(x => new { x.Id, x.Code, x.Name, x.Probability, PeriodCount = x.Periods.Count })
        .ToListAsync(ct));
});
app.MapPost("/api/umi-mom/projects", async (ProjectCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(r.Code) || r.Code.Trim().Length > 40 ||
        string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > 180 ||
        string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3 ||
        r.HorizonPeriods is < 2 or > 120 || r.DiscountRatePerPeriod is null ||
        r.DiscountRatePerPeriod <= -1m || r.DiscountRatePerPeriod > 10m ||
        r.CvarConfidence is null or <= 0m or >= 1m || r.OpeningAvailableCash is null or < 0m || r.FinanceRatePerPeriod is <= -1m or > 10m || r.ReinvestmentRatePerPeriod is <= -1m or > 10m || r.TaxRate is < 0m or > 1m)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù¾Ø±ÙˆÙ†Ø¯Ù‡ ÛŒØ§ Ù…ÙØ±ÙˆØ¶Ø§Øª Ù…Ø§Ù„ÛŒ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª."] });
    var code = r.Code.Trim().ToUpperInvariant();
    var version = (await db.Projects.Where(x => x.Code == code).Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
    var p = new InvestmentProject { Code = code, Title = r.Title.Trim(), CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(),
        Version = version, HorizonPeriods = r.HorizonPeriods, DiscountRatePerPeriod = r.DiscountRatePerPeriod.Value,
        CvarConfidence = r.CvarConfidence.Value, OpeningAvailableCash = r.OpeningAvailableCash.Value, FinanceRatePerPeriod = r.FinanceRatePerPeriod, ReinvestmentRatePerPeriod = r.ReinvestmentRatePerPeriod, TaxRate = r.TaxRate,
        AssumptionsJson = r.AssumptionsJson ?? "{}" };
    db.Projects.Add(p); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/umi-mom/projects/{p.Id}", new { p.Id, p.Code, p.Title, p.Version });
});

app.MapPost("/api/umi-mom/projects/{projectId:guid}/scenarios", async (Guid projectId, ScenarioCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
{
    if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(r.Code) || r.Code.Trim().Length > 40 || string.IsNullOrWhiteSpace(r.Name) ||
        r.Name.Trim().Length > 120 || r.Probability is null or <= 0m or > 1m)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["scenario"] = ["Ù…Ø´Ø®ØµØ§Øª Ø³Ù†Ø§Ø±ÛŒÙˆ ÛŒØ§ Ø§Ø­ØªÙ…Ø§Ù„ Ø¢Ù† Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª."] });
    var code = r.Code.Trim().ToUpperInvariant();
    if (await db.Scenarios.AnyAsync(x => x.ProjectId == projectId && x.Code == code, ct)) return Results.Conflict(new { error = "scenario_code_exists" });
    var s = new InvestmentScenario { ProjectId = projectId, Code = code, Name = r.Name.Trim(), Probability = r.Probability.Value };
    db.Scenarios.Add(s); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/umi-mom/scenarios/{s.Id}", new { s.Id, s.Code, s.Probability });
});

app.MapPost("/api/umi-mom/scenarios/{scenarioId:guid}/periods", async (Guid scenarioId, PeriodCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
{
    var s = await db.Scenarios.Include(x => x.Project).SingleOrDefaultAsync(x => x.Id == scenarioId, ct);
    if (s is null) return Results.NotFound();
    if (r.PeriodNumber < 1 || r.PeriodNumber > s.Project.HorizonPeriods || r.Revenue is null ||
        r.VariableOperatingCost is null || r.FixedOperatingCost is null || r.CapitalExpenditure is null || r.ChangeInWorkingCapital is null || r.OtherNetCashFlow is null ||
        new[] { r.Revenue, r.VariableOperatingCost, r.FixedOperatingCost, r.CapitalExpenditure, r.TaxPaid, r.DepreciationExpense, r.DebtDrawdown, r.InterestExpense, r.PrincipalRepayment, r.MaintenanceCapitalExpenditure, r.SalvageValue }.Any(x => x is < 0m) || r.MaintenanceCapitalExpenditure > r.CapitalExpenditure)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["period"] = ["Ø¯ÙˆØ±Ù‡ ÛŒØ§ Ù…Ø­Ø±Ú©â€ŒÙ‡Ø§ÛŒ Ù…Ø§Ù„ÛŒ Ù†Ø§Ù‚Øµ ÛŒØ§ Ù†Ø§Ù…Ø¹ØªØ¨Ø± Ø§Ø³ØªØ› Ù…Ù‚Ø¯Ø§Ø± Ù†Ø§Ù…Ø´Ø®Øµ Ù†Ø¨Ø§ÛŒØ¯ ØµÙØ± ÙØ±Ø¶ Ø´ÙˆØ¯."] });
    if (await db.Periods.AnyAsync(x => x.ScenarioId == scenarioId && x.PeriodNumber == r.PeriodNumber, ct)) return Results.Conflict(new { error = "period_already_exists" });
    var p = new InvestmentPeriod { ScenarioId = scenarioId, PeriodNumber = r.PeriodNumber, Revenue = r.Revenue.Value,
        VariableOperatingCost = r.VariableOperatingCost.Value, FixedOperatingCost = r.FixedOperatingCost.Value,
        CapitalExpenditure = r.CapitalExpenditure.Value, TaxPaid = r.TaxPaid, DepreciationExpense = r.DepreciationExpense,
        ChangeInWorkingCapital = r.ChangeInWorkingCapital.Value, OtherNetCashFlow = r.OtherNetCashFlow.Value, DebtDrawdown = r.DebtDrawdown, InterestExpense = r.InterestExpense, PrincipalRepayment = r.PrincipalRepayment, MaintenanceCapitalExpenditure = r.MaintenanceCapitalExpenditure, SalvageValue = r.SalvageValue };
    db.Periods.Add(p); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/umi-mom/periods/{p.Id}", new { p.Id, p.PeriodNumber, p.NetCashFlow });
});

app.MapPost("/api/umi-mom/scenarios/{scenarioId:guid}/loan-schedule/preview", async (Guid scenarioId, LoanScheduleRequest request, UmiMomDbContext db, CancellationToken ct) =>
{
    var scenario = await db.Scenarios.AsNoTracking().Include(x => x.Project).SingleOrDefaultAsync(x => x.Id == scenarioId, ct);
    if (scenario is null) return Results.NotFound();
    if (request.TotalPeriods > scenario.Project.HorizonPeriods)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["TotalPeriods"] = ["Loan tenor cannot exceed the scenario evaluation horizon."] });
    try { return Results.Ok(LoanAmortizationCalculator.Calculate(request)); }
    catch (ArgumentOutOfRangeException ex)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]> { [ex.ParamName ?? "loan"] = [ex.Message] });
    }
});
app.MapGet("/api/umi-mom/projects/{projectId:guid}/evaluation", async (Guid projectId, UmiMomDbContext db, InvestmentEvaluationService evaluator, CancellationToken ct) =>
{
    var p = await db.Projects.AsNoTracking().Include(x => x.Scenarios).ThenInclude(x => x.Periods).SingleOrDefaultAsync(x => x.Id == projectId, ct);
    if (p is null) return Results.NotFound();
    var result = evaluator.Evaluate(p);
    return result.IsComplete ? Results.Ok(result) : Results.UnprocessableEntity(new { error = "evaluation_inputs_incomplete", missing = result.MissingInputs });
});
app.MapOrderEconomicEndpoints();
app.MapMarketIntelligenceEndpoints();
app.MapMarketOpportunityEndpoints();
app.MapExternalConnectorEndpoints();
app.MapLoanScheduleApplicationEndpoints();
app.MapPlanningOptimizerEndpoints();
app.MapEngineeringEndpoints();
app.MapProductionEndpoints();
app.MapInventoryEndpoints();
app.Run();

public partial class Program { }
public sealed record ProjectCreateRequest(string? Code, string? Title, string? CurrencyCode, int HorizonPeriods,
    decimal? DiscountRatePerPeriod, decimal? CvarConfidence, decimal? OpeningAvailableCash, string? AssumptionsJson, decimal? FinanceRatePerPeriod, decimal? ReinvestmentRatePerPeriod, decimal? TaxRate);
public sealed record ScenarioCreateRequest(string? Code, string? Name, decimal? Probability);
public sealed record PeriodCreateRequest(int PeriodNumber, decimal? Revenue, decimal? VariableOperatingCost,
    decimal? FixedOperatingCost, decimal? CapitalExpenditure, decimal? TaxPaid, decimal? DepreciationExpense, decimal? ChangeInWorkingCapital, decimal? OtherNetCashFlow, decimal? DebtDrawdown, decimal? InterestExpense, decimal? PrincipalRepayment, decimal? MaintenanceCapitalExpenditure, decimal? SalvageValue);

public sealed class UmiMomDbContext(DbContextOptions<UmiMomDbContext> options) : IdentityDbContext<IdentityUser, IdentityRole, string>(options)
{
    public DbSet<InvestmentProject> Projects => Set<InvestmentProject>();
    public DbSet<InvestmentScenario> Scenarios => Set<InvestmentScenario>();
    public DbSet<InvestmentPeriod> Periods => Set<InvestmentPeriod>();
    public DbSet<OrderEconomicCase> OrderEconomicCases => Set<OrderEconomicCase>();
    public DbSet<MarketSalesObservation> MarketSales => Set<MarketSalesObservation>();
    public DbSet<MarketPriceObservation> MarketPrices => Set<MarketPriceObservation>();
    public DbSet<MarketForecastRun> MarketForecasts => Set<MarketForecastRun>();
    public DbSet<ScheduleRun> ScheduleRuns => Set<ScheduleRun>();
    public DbSet<UmiMomEngineeringItem> EngineeringItems => Set<UmiMomEngineeringItem>();
    public DbSet<UmiMomEngineeringBom> EngineeringBoms => Set<UmiMomEngineeringBom>();
    public DbSet<UmiMomEngineeringBomLine> EngineeringBomLines => Set<UmiMomEngineeringBomLine>();
    public DbSet<UmiMomWorkCenter> WorkCenters => Set<UmiMomWorkCenter>();
    public DbSet<UmiMomRoutingOperation> RoutingOperations => Set<UmiMomRoutingOperation>();
    public DbSet<UmiMomInventoryLot> InventoryLots => Set<UmiMomInventoryLot>();
    public DbSet<UmiMomInventoryMovement> InventoryMovements => Set<UmiMomInventoryMovement>();
    public DbSet<UmiMomMaterialReservation> MaterialReservations => Set<UmiMomMaterialReservation>();
    public DbSet<MarketOpportunity> MarketOpportunities => Set<MarketOpportunity>();
    public DbSet<MarketOpportunityScoreSnapshot> MarketOpportunityScores => Set<MarketOpportunityScoreSnapshot>();
    public DbSet<ExternalConnectorProfile> ExternalConnectorProfiles => Set<ExternalConnectorProfile>();
    public DbSet<ExternalDataSnapshot> ExternalDataSnapshots => Set<ExternalDataSnapshot>();
    public DbSet<UmiMomSecurityAuditEvent> SecurityAuditEvents => Set<UmiMomSecurityAuditEvent>();
    private void EnsureSecurityAuditAppendOnly()
    {
        if (ChangeTracker.Entries<UmiMomSecurityAuditEvent>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Security audit events are append-only.");
    }
    public override int SaveChanges() { EnsureSecurityAuditAppendOnly(); return base.SaveChanges(); }
    public override int SaveChanges(bool acceptAllChangesOnSuccess) { EnsureSecurityAuditAppendOnly(); return base.SaveChanges(acceptAllChangesOnSuccess); }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { EnsureSecurityAuditAppendOnly(); return base.SaveChangesAsync(cancellationToken); }
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) { EnsureSecurityAuditAppendOnly(); return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken); }
    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        m.ApplyConfiguration(new OrderEconomicCaseConfiguration());
        m.ApplyConfiguration(new MarketSalesConfiguration());
        m.ApplyConfiguration(new MarketPriceConfiguration());
        m.ApplyConfiguration(new MarketForecastConfiguration());
        m.ApplyConfiguration(new ScheduleRunConfiguration());
        m.ApplyConfiguration(new UmiMomEngineeringItemConfiguration());
        m.ApplyConfiguration(new UmiMomEngineeringBomConfiguration());
        m.ApplyConfiguration(new UmiMomEngineeringBomLineConfiguration());
        m.ApplyConfiguration(new UmiMomWorkCenterConfiguration());
        m.ApplyConfiguration(new UmiMomRoutingOperationConfiguration());
        m.ApplyConfiguration(new UmiMomInventoryLotConfiguration());
        m.ApplyConfiguration(new UmiMomInventoryMovementConfiguration());
        m.ApplyConfiguration(new UmiMomMaterialReservationConfiguration());
        m.ApplyConfiguration(new MarketOpportunityConfiguration());
        m.ApplyConfiguration(new MarketOpportunityScoreConfiguration());
        m.ApplyConfiguration(new ExternalConnectorProfileConfiguration());
        m.ApplyConfiguration(new ExternalDataSnapshotConfiguration());
        m.Entity<UmiMomSecurityAuditEvent>(b => { b.HasKey(x => x.Id); b.HasIndex(x => x.OccurredAtUtc); b.HasIndex(x => new { x.EventType, x.OccurredAtUtc }); b.Property(x => x.EventType).HasMaxLength(80).IsRequired(); b.Property(x => x.ActorUserId).HasMaxLength(450); b.Property(x => x.ActorUserName).HasMaxLength(120); b.Property(x => x.TargetUserId).HasMaxLength(450); b.Property(x => x.TargetUserName).HasMaxLength(120); b.Property(x => x.RemoteIp).HasMaxLength(64); b.Property(x => x.UserAgent).HasMaxLength(256); b.Property(x => x.DetailsJson).HasMaxLength(4000); });
        m.Entity<InvestmentProject>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.Code,x.Version}).IsUnique(); b.Property(x=>x.Code).HasMaxLength(40).IsRequired(); b.Property(x=>x.Title).HasMaxLength(180).IsRequired(); b.Property(x=>x.CurrencyCode).HasMaxLength(3).IsRequired(); b.Property(x=>x.DiscountRatePerPeriod).HasPrecision(18,8); b.Property(x=>x.FinanceRatePerPeriod).HasPrecision(18,8); b.Property(x=>x.ReinvestmentRatePerPeriod).HasPrecision(18,8); b.Property(x=>x.TaxRate).HasPrecision(9,6); b.Property(x=>x.CvarConfidence).HasPrecision(9,6); b.Property(x=>x.OpeningAvailableCash).HasPrecision(18,4); b.Property(x=>x.AssumptionsJson).HasMaxLength(8000); });
        m.Entity<InvestmentScenario>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.ProjectId,x.Code}).IsUnique(); b.Property(x=>x.Code).HasMaxLength(40).IsRequired(); b.Property(x=>x.Name).HasMaxLength(120).IsRequired(); b.Property(x=>x.Probability).HasPrecision(9,6); b.HasOne(x=>x.Project).WithMany(x=>x.Scenarios).HasForeignKey(x=>x.ProjectId).OnDelete(DeleteBehavior.Cascade); });
        m.Entity<InvestmentPeriod>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.ScenarioId,x.PeriodNumber}).IsUnique(); foreach(var n in new[]{nameof(InvestmentPeriod.Revenue),nameof(InvestmentPeriod.VariableOperatingCost),nameof(InvestmentPeriod.FixedOperatingCost),nameof(InvestmentPeriod.CapitalExpenditure),nameof(InvestmentPeriod.ChangeInWorkingCapital),nameof(InvestmentPeriod.OtherNetCashFlow)}) b.Property<decimal>(n).HasPrecision(18,4); b.Property(x=>x.TaxPaid).HasPrecision(18,4); b.Property(x=>x.DepreciationExpense).HasPrecision(18,4); b.Property(x=>x.DebtDrawdown).HasPrecision(18,4); b.Property(x=>x.InterestExpense).HasPrecision(18,4); b.Property(x=>x.PrincipalRepayment).HasPrecision(18,4); b.Property(x=>x.MaintenanceCapitalExpenditure).HasPrecision(18,4); b.Property(x=>x.SalvageValue).HasPrecision(18,4); b.HasOne(x=>x.Scenario).WithMany(x=>x.Periods).HasForeignKey(x=>x.ScenarioId).OnDelete(DeleteBehavior.Cascade); });
    }
}
public sealed class InvestmentProject { public Guid Id{get;set;}=Guid.NewGuid(); public string Code{get;set;}=""; public string Title{get;set;}=""; public string CurrencyCode{get;set;}="IRR"; public int Version{get;set;}=1; public int HorizonPeriods{get;set;} public decimal DiscountRatePerPeriod{get;set;} public decimal CvarConfidence{get;set;}=.95m; public decimal OpeningAvailableCash{get;set;} public decimal? FinanceRatePerPeriod{get;set;} public decimal? ReinvestmentRatePerPeriod{get;set;} public decimal? TaxRate{get;set;} public string AssumptionsJson{get;set;}="{}"; public DateTime CreatedAtUtc{get;set;}=DateTime.UtcNow; public List<InvestmentScenario> Scenarios{get;set;}=[]; }
public sealed class InvestmentScenario { public Guid Id{get;set;}=Guid.NewGuid(); public Guid ProjectId{get;set;} public InvestmentProject Project{get;set;}=null!; public string Code{get;set;}=""; public string Name{get;set;}=""; public decimal Probability{get;set;} public List<InvestmentPeriod> Periods{get;set;}=[]; }
public sealed class InvestmentPeriod { public Guid Id{get;set;}=Guid.NewGuid(); public Guid ScenarioId{get;set;} public InvestmentScenario Scenario{get;set;}=null!; public int PeriodNumber{get;set;} public decimal Revenue{get;set;} public decimal VariableOperatingCost{get;set;} public decimal FixedOperatingCost{get;set;} public decimal CapitalExpenditure{get;set;} public decimal? TaxPaid{get;set;} public decimal? DepreciationExpense{get;set;} public decimal ChangeInWorkingCapital{get;set;} public decimal OtherNetCashFlow{get;set;} public decimal? DebtDrawdown{get;set;} public decimal? InterestExpense{get;set;} public decimal? PrincipalRepayment{get;set;} public decimal? MaintenanceCapitalExpenditure{get;set;} public decimal? SalvageValue{get;set;} public decimal? NetCashFlow=>TaxPaid.HasValue ? Revenue-VariableOperatingCost-FixedOperatingCost-CapitalExpenditure-TaxPaid.Value-ChangeInWorkingCapital+OtherNetCashFlow+(SalvageValue??0m) : null; }

public sealed class InvestmentEvaluationService
{
    public EvaluationResult Evaluate(InvestmentProject p)
    {
        var missing = new List<string>();
        if (p.Scenarios.Count == 0) missing.Add("At least one scenario is required.");
        if (p.HorizonPeriods < 2) missing.Add("Investment horizon must contain at least two periods.");
        if (p.DiscountRatePerPeriod <= -1m || p.DiscountRatePerPeriod > 10m) missing.Add("Discount rate is outside the supported range.");
        if (p.CvarConfidence <= 0m || p.CvarConfidence >= 1m) missing.Add("CVaR confidence must be between zero and one.");
        if (p.FinanceRatePerPeriod is <= -1m or > 10m) missing.Add("Finance rate is outside the supported range.");
        if (p.ReinvestmentRatePerPeriod is <= -1m or > 10m) missing.Add("Reinvestment rate is outside the supported range."); if (p.TaxRate is < 0m or > 1m) missing.Add("Tax rate must be between zero and one.");
        var total = p.Scenarios.Sum(x => x.Probability);
        if (Math.Abs(total - 1m) > .000001m || p.Scenarios.Any(x => x.Probability <= 0m || x.Probability > 1m))
            missing.Add($"Scenario probabilities total {total}; positive probabilities summing to one are required.");

        foreach (var scenario in p.Scenarios)
        {
            var periods = scenario.Periods.OrderBy(x => x.PeriodNumber).ToArray();
            if (periods.Length != p.HorizonPeriods || periods.Where((x, i) => x.PeriodNumber != i + 1).Any())
                missing.Add($"Scenario {scenario.Code} must contain all {p.HorizonPeriods} consecutive periods.");
            if (periods.Any(x => x.Revenue < 0m || x.VariableOperatingCost < 0m || x.FixedOperatingCost < 0m ||
                x.CapitalExpenditure < 0m || x.TaxPaid is < 0m || x.DepreciationExpense is < 0m || x.DebtDrawdown is < 0m || x.InterestExpense is < 0m ||
                x.PrincipalRepayment < 0m || x.MaintenanceCapitalExpenditure < 0m || x.SalvageValue < 0m))
                missing.Add($"Scenario {scenario.Code} contains a negative non-negative financial driver.");
            if (periods.Any(x => x.TaxPaid is null) && !p.TaxRate.HasValue) missing.Add("Scenario requires explicit tax paid or a project tax rate.");
            if (p.TaxRate.HasValue && periods.Any(x => !x.TaxPaid.HasValue && !x.DepreciationExpense.HasValue)) missing.Add("Automatic operating tax calculation requires depreciation.");
            if (periods.Any(x => x.MaintenanceCapitalExpenditure > x.CapitalExpenditure)) missing.Add($"Scenario {scenario.Code} maintenance capex cannot exceed total capex.");
        }
        if (missing.Count > 0) return EvaluationResult.Incomplete(p.Id, missing);

        var rows = p.Scenarios.Select(s =>
        {
            var periods = s.Periods.OrderBy(x => x.PeriodNumber).ToArray();
            var flows = periods.Select(x => NetCashFlow(p, x)).ToArray();
            var npv = flows.Select((v, i) => v / (decimal)Math.Pow(1d + (double)p.DiscountRatePerPeriod, i)).Sum();
            var cash = p.OpeningAvailableCash;
            var deficit = 0m;
            foreach (var flow in flows) { cash += flow; deficit = Math.Max(deficit, -cash); }

            var financingComplete = periods.All(x => x.DebtDrawdown.HasValue && x.InterestExpense.HasValue &&
                x.PrincipalRepayment.HasValue && x.MaintenanceCapitalExpenditure.HasValue);
            decimal? minimumDscr = null;
            decimal? equityIrr = null;
            if (financingComplete)
            {
                var debtServiceRatios = periods.Select(x =>
                {
                    var debtService = x.InterestExpense!.Value + x.PrincipalRepayment!.Value;
                    var cfads = x.Revenue - x.VariableOperatingCost - x.FixedOperatingCost - ResolveEquityTax(p, x)!.Value -
                        x.ChangeInWorkingCapital - x.MaintenanceCapitalExpenditure!.Value;
                    return debtService > 0m ? (decimal?)(cfads / debtService) : null;
                }).Where(x => x.HasValue).Select(x => x!.Value).ToArray();
                if (debtServiceRatios.Length > 0) minimumDscr = debtServiceRatios.Min();
                var equityFlows = periods.Select(x => NetCashFlow(p, x) + ResolveTax(p, x) - ResolveEquityTax(p, x)!.Value + x.DebtDrawdown!.Value -
                    x.InterestExpense!.Value - x.PrincipalRepayment!.Value).ToArray();
                equityIrr = TryIrr(equityFlows);
            }

            var mirr = p.FinanceRatePerPeriod.HasValue && p.ReinvestmentRatePerPeriod.HasValue
                ? TryMirr(flows, p.FinanceRatePerPeriod.Value, p.ReinvestmentRatePerPeriod.Value) : null;
            var taxTrace = periods.Select(x => new PeriodTaxEvaluation(x.PeriodNumber, ResolveTax(p, x), ResolveEquityTax(p, x), p.TaxRate, x.DepreciationExpense.HasValue ? x.Revenue - x.VariableOperatingCost - x.FixedOperatingCost - x.DepreciationExpense.Value : null, x.DepreciationExpense.HasValue && x.InterestExpense.HasValue ? x.Revenue - x.VariableOperatingCost - x.FixedOperatingCost - x.DepreciationExpense.Value - x.InterestExpense.Value : null, x.TaxPaid.HasValue ? "manual" : "rate_based")).ToArray();
            return new ScenarioEvaluation(s.Code, s.Probability, npv, deficit, TryIrr(flows), mirr,
                Payback(flows, null), Payback(flows, p.DiscountRatePerPeriod),
                ProfitabilityIndex(flows, p.DiscountRatePerPeriod), minimumDscr, equityIrr, financingComplete, taxTrace);
        }).ToArray();

        var expected = rows.Sum(x => x.Probability * x.Npv);
        var probabilityLoss = rows.Where(x => x.Npv < 0m).Sum(x => x.Probability);
        var expectedLoss = rows.Sum(x => x.Probability * Math.Max(0m, -x.Npv));
        var cvar = WeightedEs(rows.Select(x => (Loss: Math.Max(0m, -x.Npv), x.Probability)), p.CvarConfidence);
        return new EvaluationResult(p.Id, true, [], expected, probabilityLoss, expectedLoss, cvar,
            rows.Min(x => x.Npv), rows.Max(x => x.Npv), rows);
    }

    private static decimal ResolveTax(InvestmentProject project, InvestmentPeriod period) { if (period.TaxPaid.HasValue) return period.TaxPaid.Value; var taxableIncome = period.Revenue - period.VariableOperatingCost - period.FixedOperatingCost - period.DepreciationExpense!.Value; return Math.Max(0m, taxableIncome) * project.TaxRate!.Value; }
    private static decimal? ResolveEquityTax(InvestmentProject project, InvestmentPeriod period) { if (period.TaxPaid.HasValue) return period.TaxPaid.Value; if (!period.InterestExpense.HasValue) return null; var taxableIncome = period.Revenue - period.VariableOperatingCost - period.FixedOperatingCost - period.DepreciationExpense!.Value - period.InterestExpense.Value; return Math.Max(0m, taxableIncome) * project.TaxRate!.Value; }
    private static decimal NetCashFlow(InvestmentProject project, InvestmentPeriod period) => period.Revenue - period.VariableOperatingCost - period.FixedOperatingCost - period.CapitalExpenditure - ResolveTax(project, period) - period.ChangeInWorkingCapital + period.OtherNetCashFlow + (period.SalvageValue ?? 0m);
    private static decimal? TryIrr(IReadOnlyList<decimal> flows)
    {
        var signs = flows.Where(x => x != 0m).Select(Math.Sign).Distinct().Count();
        if (flows.Count < 2 || signs != 2) return null;
        double Npv(double rate) => flows.Select((value, index) => (double)value / Math.Pow(1d + rate, index)).Sum();
        var low = -0.9999d;
        var high = 10d;
        var lowValue = Npv(low);
        var highValue = Npv(high);
        if (double.IsNaN(lowValue) || double.IsNaN(highValue) || lowValue * highValue > 0d) return null;
        for (var i = 0; i < 180; i++)
        {
            var mid = (low + high) / 2d;
            var midValue = Npv(mid);
            if (Math.Abs(midValue) < 1e-10) return (decimal)mid;
            if (Math.Sign(midValue) == Math.Sign(lowValue)) { low = mid; lowValue = midValue; }
            else { high = mid; highValue = midValue; }
        }
        return (decimal)((low + high) / 2d);
    }

    private static decimal? TryMirr(IReadOnlyList<decimal> flows, decimal financeRate, decimal reinvestmentRate)
    {
        if (flows.Count < 2 || financeRate <= -1m || reinvestmentRate <= -1m) return null;
        var periods = flows.Count - 1;
        var presentValueOfOutflows = flows.Select((v, i) => v < 0m
            ? (double)(-v) / Math.Pow(1d + (double)financeRate, i) : 0d).Sum();
        var futureValueOfInflows = flows.Select((v, i) => v > 0m
            ? (double)v * Math.Pow(1d + (double)reinvestmentRate, periods - i) : 0d).Sum();
        if (presentValueOfOutflows <= 0d || futureValueOfInflows <= 0d) return null;
        return (decimal)(Math.Pow(futureValueOfInflows / presentValueOfOutflows, 1d / periods) - 1d);
    }

    private static decimal? Payback(IReadOnlyList<decimal> flows, decimal? discountRate)
    {
        var cumulative = 0m;
        for (var i = 0; i < flows.Count; i++)
        {
            var flow = discountRate.HasValue
                ? flows[i] / (decimal)Math.Pow(1d + (double)discountRate.Value, i)
                : flows[i];
            if (flow > 0m && cumulative + flow >= 0m)
                return i == 0 ? 0m : (i - 1) + (-cumulative / flow);
            cumulative += flow;
        }
        return null;
    }

    private static decimal? ProfitabilityIndex(IReadOnlyList<decimal> flows, decimal discountRate)
    {
        var positive = 0m;
        var negative = 0m;
        for (var i = 0; i < flows.Count; i++)
        {
            var discounted = flows[i] / (decimal)Math.Pow(1d + (double)discountRate, i);
            if (discounted > 0m) positive += discounted;
            else negative += -discounted;
        }
        return negative == 0m ? null : positive / negative;
    }

    private static decimal WeightedEs(IEnumerable<(decimal Loss, decimal Probability)> values, decimal confidence)
    {
        var tail = 1m - confidence;
        var used = 0m;
        var loss = 0m;
        foreach (var x in values.OrderByDescending(x => x.Loss))
        {
            var take = Math.Min(x.Probability, tail - used);
            if (take > 0m) { loss += take * x.Loss; used += take; }
            if (used >= tail) break;
        }
        return used == 0m ? 0m : loss / used;
    }
}
public sealed record ScenarioEvaluation(string Code, decimal Probability, decimal Npv, decimal PeakCashDeficit,
    decimal? Irr, decimal? Mirr, decimal? PaybackPeriod, decimal? DiscountedPaybackPeriod,
    decimal? ProfitabilityIndex, decimal? MinimumDscr, decimal? EquityIrr, bool FinancingMetricsComplete, IReadOnlyList<PeriodTaxEvaluation> TaxTrace);
public sealed record PeriodTaxEvaluation(int PeriodNumber, decimal TaxPaid, decimal? EquityTaxPaid, decimal? TaxRate, decimal? TaxableIncome, decimal? EquityTaxableIncome, string Method);

public sealed record EvaluationResult(Guid ProjectId,bool IsComplete,IReadOnlyList<string> MissingInputs,decimal? ExpectedNpv,decimal? ProbabilityOfLoss,decimal? ExpectedLoss,decimal? CvarLoss,decimal? WorstCaseNpv,decimal? BestCaseNpv,IReadOnlyList<ScenarioEvaluation> Scenarios){public static EvaluationResult Incomplete(Guid id,IReadOnlyList<string> missing)=>new(id,false,missing,null,null,null,null,null,null,[]);}
