using System.Text;
using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public sealed class Emergency503PagePublisher(PortalDbContext db, IConfiguration configuration, IWebHostEnvironment environment, ILogger<Emergency503PagePublisher> logger)
{
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        var template = Path.Combine(environment.WebRootPath, "503.html");
        if (!File.Exists(template)) return;
        var companies = await db.Companies.IgnoreQueryFilters().AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).Take(20).ToListAsync(ct);
        var branding = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal", "Branding");
        string? logo = null;
        foreach (var company in companies)
        {
            var folder = Path.Combine(branding, company.Id.ToString());
            var file = new[] { ".png", ".jpg", ".webp" }.Select(ext => Path.Combine(folder, "logo" + ext)).FirstOrDefault(File.Exists);
            if (file is null || new FileInfo(file).Length > 3 * 1024 * 1024) continue;
            var mime = Path.GetExtension(file).ToLowerInvariant() switch { ".png" => "image/png", ".jpg" => "image/jpeg", ".webp" => "image/webp", _ => "application/octet-stream" };
            var data = Convert.ToBase64String(await File.ReadAllBytesAsync(file, ct));
            logo = $"<img src=\"data:{mime};base64,{data}\" alt=\"نشان {HtmlEncoder.Default.Encode(company.Name)}\" />";
            break;
        }
        var names = new StringBuilder();
        foreach (var company in companies)
            names.Append("<span class=\"company-chip\">").Append(HtmlEncoder.Default.Encode(company.Name)).Append("</span>");
        var html = (await File.ReadAllTextAsync(template, ct))
            .Replace("{{COMPANY_LOGO}}", logo ?? "<span aria-hidden=\"true\">س</span>", StringComparison.Ordinal)
            .Replace("{{ACTIVE_COMPANIES}}", names.ToString(), StringComparison.Ordinal);
        var root = configuration["Portal:PrivateStoragePath"];
        if (string.IsNullOrWhiteSpace(root)) root = Path.Combine(Path.GetPathRoot(environment.ContentRootPath) ?? "C:\\", "SabaWorkPortal_Data");
        var folderPath = Path.Combine(root, "Errors");
        Directory.CreateDirectory(folderPath);
        var destination = Path.Combine(folderPath, "503.html");
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await File.WriteAllTextAsync(temp, html, new UTF8Encoding(false), ct); File.Move(temp, destination, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
        logger.LogInformation("Emergency 503 page refreshed for {Count} active companies.", companies.Count);
    }
}

public sealed class Emergency503PageRefreshService(IServiceScopeFactory scopes, ILogger<Emergency503PageRefreshService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<Emergency503PagePublisher>().RefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Emergency 503 page refresh failed."); }
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}