using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class UpdatesModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    public sealed record ReleaseEntry(
        string Version,
        DateTime ReleasedAtUtc,
        string Title,
        string Summary,
        IReadOnlyList<string> Added,
        IReadOnlyList<string> Fixed,
        IReadOnlyList<string> Changed,
        string? Status = null,
        DateTime? LastCommitAtUtc = null,
        string? CommitSha = null);

    public IReadOnlyList<ReleaseEntry> Releases { get; private set; } = [];
    public ReleaseEntry? LatestRelease => Releases.FirstOrDefault();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null)
            return Forbid();

        var isMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId.Value
                && x.UserId == userId
                && x.IsActive, cancellationToken);

        if (!isMember && !User.IsInRole("SuperAdmin"))
            return Forbid();

        var manifestPath = Path.Combine(environment.WebRootPath, "release-notes.json");
        if (!System.IO.File.Exists(manifestPath))
            return Page();

        await using var stream = System.IO.File.OpenRead(manifestPath);
        var releases = await JsonSerializer.DeserializeAsync<List<ReleaseEntry>>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken);

        Releases = releases?
            .Where(x => !string.IsNullOrWhiteSpace(x.Version) && !string.IsNullOrWhiteSpace(x.Title))
            .OrderByDescending(x => x.ReleasedAtUtc)
            .ToList() ?? [];

        return Page();
    }
}