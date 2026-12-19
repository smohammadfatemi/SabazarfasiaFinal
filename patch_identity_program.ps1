$p='C:\SabaWorkPortal-umi-mom\standalone\UmiMom.Api\Program.cs'
$s=[IO.File]::ReadAllText($p,[Text.Encoding]::UTF8)
if(-not $s.Contains('using Microsoft.AspNetCore.Identity;')){$s=$s.Replace('using Microsoft.EntityFrameworkCore;','using Microsoft.EntityFrameworkCore;' + [Environment]::NewLine + 'using Microsoft.AspNetCore.Identity;' + [Environment]::NewLine + 'using Microsoft.AspNetCore.Identity.EntityFrameworkCore;' + [Environment]::NewLine + 'using Microsoft.AspNetCore.Antiforgery;')}
$needle='builder.Services.AddDbContext<UmiMomDbContext>(o => o.UseSqlite($"Data Source={databasePath};Foreign Keys=True"));'
$identity=@'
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
'@
if(-not $s.Contains('builder.Services.AddIdentity<IdentityUser, IdentityRole>')){$s=$s.Replace($needle,$needle+[Environment]::NewLine+$identity)}
$old='app.UseStaticFiles();'
$new=@'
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
    if (unsafeMethod && context.User.Identity?.IsAuthenticated == true && path.StartsWithSegments("/api"))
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
'@
if(-not $s.Contains('app.UseAuthentication();')){$s=$s.Replace($old,$new)}
$s=$s.Replace('    await db.Database.MigrateAsync();','    await db.Database.MigrateAsync();')
$s=$s.Replace('}' + [Environment]::NewLine + [Environment]::NewLine + 'app.MapGet("/api/umi-mom/projects"', '}' + [Environment]::NewLine + 'await UmiMomIdentityBootstrapper.SeedAsync(app.Services);' + [Environment]::NewLine + 'app.MapUmiMomAuthentication();' + [Environment]::NewLine + [Environment]::NewLine + 'app.MapGet("/api/umi-mom/projects"')
$s=$s.Replace('public sealed class UmiMomDbContext(DbContextOptions<UmiMomDbContext> options) : DbContext(options)','public sealed class UmiMomDbContext(DbContextOptions<UmiMomDbContext> options) : IdentityDbContext<IdentityUser, IdentityRole, string>(options)')
$s=$s.Replace('    protected override void OnModelCreating(ModelBuilder m)' + [Environment]::NewLine + '    {' + [Environment]::NewLine + '        m.ApplyConfiguration', '    protected override void OnModelCreating(ModelBuilder m)' + [Environment]::NewLine + '    {' + [Environment]::NewLine + '        base.OnModelCreating(m);' + [Environment]::NewLine + '        m.ApplyConfiguration')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($false))
