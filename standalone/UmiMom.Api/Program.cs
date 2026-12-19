using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;

var builder = WebApplication.CreateBuilder(args);
var dataDirectory = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
if (string.IsNullOrWhiteSpace(dataDirectory)) dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
Directory.CreateDirectory(dataDirectory);
var databasePath = Path.Combine(dataDirectory, "umi-mom.db");
builder.Services.AddDbContext<UmiMomDbContext>(o => o.UseSqlite($"Data Source={databasePath};Foreign Keys=True"));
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
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.HttpOnly = false;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddAuthorization();
builder.Services.AddScoped<InvestmentEvaluationService>();
builder.Services.AddScoped<OrderEconomicEvaluationService>();
builder.Services.AddScoped<MarketDemandForecastService>();
builder.Services.AddScoped<MarketOpportunityScoringService>();
builder.Services.AddScoped<SqlServerReadOnlyConnector>();
var optimizerUrl = Environment.GetEnvironmentVariable("UMIMOM_OPTIMIZER_URL") ?? "http://127.0.0.1:8001";
builder.Services.AddHttpClient<UmiMomOptimizerClient>(client => { client.BaseAddress = new Uri(optimizerUrl); client.Timeout = TimeSpan.FromSeconds(150); });
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api/umi-mom") && !path.Equals("/api/umi-mom/health", StringComparison.OrdinalIgnoreCase))
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        if (path.StartsWithSegments("/api/umi-mom/connectors") &&
            !context.User.IsInRole("Admin") && !context.User.IsInRole("DataAdmin"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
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
app.MapGet("/api/umi-mom/health", () => Results.Ok(new { status = "ok", product = "UMI-MOM", storageMode = "standalone-sqlite", version = "0.1.0" }));
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UmiMomDbContext>();
    await db.Database.MigrateAsync();
}
await UmiMomIdentityBootstrapper.SeedAsync(app.Services);
app.MapUmiMomAuthentication();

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
        r.CvarConfidence is null or <= 0m or >= 1m || r.OpeningAvailableCash is null or < 0m)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["اطلاعات پرونده یا مفروضات مالی معتبر نیست."] });
    var code = r.Code.Trim().ToUpperInvariant();
    var version = (await db.Projects.Where(x => x.Code == code).Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
    var p = new InvestmentProject { Code = code, Title = r.Title.Trim(), CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(),
        Version = version, HorizonPeriods = r.HorizonPeriods, DiscountRatePerPeriod = r.DiscountRatePerPeriod.Value,
        CvarConfidence = r.CvarConfidence.Value, OpeningAvailableCash = r.OpeningAvailableCash.Value,
        AssumptionsJson = r.AssumptionsJson ?? "{}" };
    db.Projects.Add(p); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/umi-mom/projects/{p.Id}", new { p.Id, p.Code, p.Title, p.Version });
});

app.MapPost("/api/umi-mom/projects/{projectId:guid}/scenarios", async (Guid projectId, ScenarioCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
{
    if (!await db.Projects.AnyAsync(x => x.Id == projectId, ct)) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(r.Code) || r.Code.Trim().Length > 40 || string.IsNullOrWhiteSpace(r.Name) ||
        r.Name.Trim().Length > 120 || r.Probability is null or <= 0m or > 1m)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["scenario"] = ["مشخصات سناریو یا احتمال آن معتبر نیست."] });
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
        r.VariableOperatingCost is null || r.FixedOperatingCost is null || r.CapitalExpenditure is null || r.TaxPaid is null || r.ChangeInWorkingCapital is null || r.OtherNetCashFlow is null ||
        new[] { r.Revenue, r.VariableOperatingCost, r.FixedOperatingCost, r.CapitalExpenditure, r.TaxPaid }.Any(x => x < 0m))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["period"] = ["دوره یا محرک‌های مالی ناقص یا نامعتبر است؛ مقدار نامشخص نباید صفر فرض شود."] });
    if (await db.Periods.AnyAsync(x => x.ScenarioId == scenarioId && x.PeriodNumber == r.PeriodNumber, ct)) return Results.Conflict(new { error = "period_already_exists" });
    var p = new InvestmentPeriod { ScenarioId = scenarioId, PeriodNumber = r.PeriodNumber, Revenue = r.Revenue.Value,
        VariableOperatingCost = r.VariableOperatingCost.Value, FixedOperatingCost = r.FixedOperatingCost.Value,
        CapitalExpenditure = r.CapitalExpenditure.Value, TaxPaid = r.TaxPaid.Value,
        ChangeInWorkingCapital = r.ChangeInWorkingCapital.Value, OtherNetCashFlow = r.OtherNetCashFlow.Value };
    db.Periods.Add(p); await db.SaveChangesAsync(ct);
    return Results.Created($"/api/umi-mom/periods/{p.Id}", new { p.Id, p.PeriodNumber, p.NetCashFlow });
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
app.MapPlanningOptimizerEndpoints();
app.Run();

public partial class Program { }
public sealed record ProjectCreateRequest(string? Code, string? Title, string? CurrencyCode, int HorizonPeriods,
    decimal? DiscountRatePerPeriod, decimal? CvarConfidence, decimal? OpeningAvailableCash, string? AssumptionsJson);
public sealed record ScenarioCreateRequest(string? Code, string? Name, decimal? Probability);
public sealed record PeriodCreateRequest(int PeriodNumber, decimal? Revenue, decimal? VariableOperatingCost,
    decimal? FixedOperatingCost, decimal? CapitalExpenditure, decimal? TaxPaid, decimal? ChangeInWorkingCapital, decimal? OtherNetCashFlow);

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
    public DbSet<MarketOpportunity> MarketOpportunities => Set<MarketOpportunity>();
    public DbSet<MarketOpportunityScoreSnapshot> MarketOpportunityScores => Set<MarketOpportunityScoreSnapshot>();
    public DbSet<ExternalConnectorProfile> ExternalConnectorProfiles => Set<ExternalConnectorProfile>();
    public DbSet<ExternalDataSnapshot> ExternalDataSnapshots => Set<ExternalDataSnapshot>();
    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        m.ApplyConfiguration(new OrderEconomicCaseConfiguration());
        m.ApplyConfiguration(new MarketSalesConfiguration());
        m.ApplyConfiguration(new MarketPriceConfiguration());
        m.ApplyConfiguration(new MarketForecastConfiguration());
        m.ApplyConfiguration(new ScheduleRunConfiguration());
        m.ApplyConfiguration(new MarketOpportunityConfiguration());
        m.ApplyConfiguration(new MarketOpportunityScoreConfiguration());
        m.ApplyConfiguration(new ExternalConnectorProfileConfiguration());
        m.ApplyConfiguration(new ExternalDataSnapshotConfiguration());
        m.Entity<InvestmentProject>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.Code,x.Version}).IsUnique(); b.Property(x=>x.Code).HasMaxLength(40).IsRequired(); b.Property(x=>x.Title).HasMaxLength(180).IsRequired(); b.Property(x=>x.CurrencyCode).HasMaxLength(3).IsRequired(); b.Property(x=>x.DiscountRatePerPeriod).HasPrecision(18,8); b.Property(x=>x.CvarConfidence).HasPrecision(9,6); b.Property(x=>x.OpeningAvailableCash).HasPrecision(18,4); b.Property(x=>x.AssumptionsJson).HasMaxLength(8000); });
        m.Entity<InvestmentScenario>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.ProjectId,x.Code}).IsUnique(); b.Property(x=>x.Code).HasMaxLength(40).IsRequired(); b.Property(x=>x.Name).HasMaxLength(120).IsRequired(); b.Property(x=>x.Probability).HasPrecision(9,6); b.HasOne(x=>x.Project).WithMany(x=>x.Scenarios).HasForeignKey(x=>x.ProjectId).OnDelete(DeleteBehavior.Cascade); });
        m.Entity<InvestmentPeriod>(b => { b.HasKey(x=>x.Id); b.HasIndex(x=>new{x.ScenarioId,x.PeriodNumber}).IsUnique(); foreach(var n in new[]{nameof(InvestmentPeriod.Revenue),nameof(InvestmentPeriod.VariableOperatingCost),nameof(InvestmentPeriod.FixedOperatingCost),nameof(InvestmentPeriod.CapitalExpenditure),nameof(InvestmentPeriod.TaxPaid),nameof(InvestmentPeriod.ChangeInWorkingCapital),nameof(InvestmentPeriod.OtherNetCashFlow)}) b.Property<decimal>(n).HasPrecision(18,4); b.HasOne(x=>x.Scenario).WithMany(x=>x.Periods).HasForeignKey(x=>x.ScenarioId).OnDelete(DeleteBehavior.Cascade); });
    }
}
public sealed class InvestmentProject { public Guid Id{get;set;}=Guid.NewGuid(); public string Code{get;set;}=""; public string Title{get;set;}=""; public string CurrencyCode{get;set;}="IRR"; public int Version{get;set;}=1; public int HorizonPeriods{get;set;} public decimal DiscountRatePerPeriod{get;set;} public decimal CvarConfidence{get;set;}=.95m; public decimal OpeningAvailableCash{get;set;} public string AssumptionsJson{get;set;}="{}"; public DateTime CreatedAtUtc{get;set;}=DateTime.UtcNow; public List<InvestmentScenario> Scenarios{get;set;}=[]; }
public sealed class InvestmentScenario { public Guid Id{get;set;}=Guid.NewGuid(); public Guid ProjectId{get;set;} public InvestmentProject Project{get;set;}=null!; public string Code{get;set;}=""; public string Name{get;set;}=""; public decimal Probability{get;set;} public List<InvestmentPeriod> Periods{get;set;}=[]; }
public sealed class InvestmentPeriod { public Guid Id{get;set;}=Guid.NewGuid(); public Guid ScenarioId{get;set;} public InvestmentScenario Scenario{get;set;}=null!; public int PeriodNumber{get;set;} public decimal Revenue{get;set;} public decimal VariableOperatingCost{get;set;} public decimal FixedOperatingCost{get;set;} public decimal CapitalExpenditure{get;set;} public decimal TaxPaid{get;set;} public decimal ChangeInWorkingCapital{get;set;} public decimal OtherNetCashFlow{get;set;} public decimal NetCashFlow=>Revenue-VariableOperatingCost-FixedOperatingCost-CapitalExpenditure-TaxPaid-ChangeInWorkingCapital+OtherNetCashFlow; }

public sealed class InvestmentEvaluationService
{
    public EvaluationResult Evaluate(InvestmentProject p)
    {
        var missing=new List<string>(); if(p.Scenarios.Count==0) missing.Add("At least one scenario is required.");
        var total=p.Scenarios.Sum(x=>x.Probability); if(Math.Abs(total-1m)>.000001m) missing.Add($"Scenario probabilities total {total}; expected 1.");
        foreach(var s in p.Scenarios){var periods=s.Periods.OrderBy(x=>x.PeriodNumber).ToArray();if(periods.Length!=p.HorizonPeriods||periods.Where((x,i)=>x.PeriodNumber!=i+1).Any())missing.Add($"Scenario {s.Code} must contain all {p.HorizonPeriods} consecutive periods.");}
        if(missing.Count>0)return EvaluationResult.Incomplete(p.Id,missing);
        var rows=p.Scenarios.Select(s=>{var flows=s.Periods.OrderBy(x=>x.PeriodNumber).Select(x=>x.NetCashFlow).ToArray();var npv=flows.Select((v,i)=>v/(decimal)Math.Pow(1d+(double)p.DiscountRatePerPeriod,i)).Sum();var cash=p.OpeningAvailableCash;var deficit=0m;foreach(var flow in flows){cash+=flow;deficit=Math.Max(deficit,-cash);}return new ScenarioEvaluation(s.Code,s.Probability,npv,deficit);}).ToArray();
        var expected=rows.Sum(x=>x.Probability*x.Npv);var probabilityLoss=rows.Where(x=>x.Npv<0).Sum(x=>x.Probability);var expectedLoss=rows.Sum(x=>x.Probability*Math.Max(0m,-x.Npv));var cvar=WeightedEs(rows.Select(x=>(Loss:Math.Max(0m,-x.Npv),x.Probability)),p.CvarConfidence);
        return new EvaluationResult(p.Id,true,[],expected,probabilityLoss,expectedLoss,cvar,rows.Min(x=>x.Npv),rows.Max(x=>x.Npv),rows);
    }
    private static decimal WeightedEs(IEnumerable<(decimal Loss,decimal Probability)> values,decimal confidence){var tail=1m-confidence;var used=0m;var loss=0m;foreach(var x in values.OrderByDescending(x=>x.Loss)){var take=Math.Min(x.Probability,tail-used);if(take>0){loss+=take*x.Loss;used+=take;}if(used>=tail)break;}return used==0?0:loss/used;}
}
public sealed record ScenarioEvaluation(string Code,decimal Probability,decimal Npv,decimal PeakCashDeficit);
public sealed record EvaluationResult(Guid ProjectId,bool IsComplete,IReadOnlyList<string> MissingInputs,decimal? ExpectedNpv,decimal? ProbabilityOfLoss,decimal? ExpectedLoss,decimal? CvarLoss,decimal? WorstCaseNpv,decimal? BestCaseNpv,IReadOnlyList<ScenarioEvaluation> Scenarios){public static EvaluationResult Incomplete(Guid id,IReadOnlyList<string> missing)=>new(id,false,missing,null,null,null,null,null,null,[]);}
