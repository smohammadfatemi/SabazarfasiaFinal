using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Activity;

[Authorize]
public sealed class ArchiveModel(PortalDbContext db) : PageModel
{
    public sealed record ArchiveRow(
        long OriginalActivityLogId,
        string ActionKey,
        string Description,
        string? EntityType,
        string? EntityId,
        DateTime OccurredAt,
        DateTime ArchivedAtUtc,
        string ActorName);

    public IReadOnlyList<ArchiveRow> Items { get; private set; } = [];
    public int TotalMatching { get; private set; }
    public string? Message { get; private set; }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (companyId is null || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var membership = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role)
            .FirstOrDefaultAsync(cancellationToken);
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        if (!isSuperAdmin && membership is not ("CompanyAdmin" or "ITManager"))
            return Forbid();

        IQueryable<PortalActivityLogArchive> query = db.ActivityLogArchives.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value);

        if (Category == "security")
            query = query.Where(x => x.ActionKey.Contains("security") || x.ActionKey.Contains("login"));
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(x => x.Description.Contains(term)
                || x.ActionKey.Contains(term)
                || (x.EntityId != null && x.EntityId.Contains(term))
                || x.UserId.Contains(term));
        }

        TotalMatching = await query.CountAsync(cancellationToken);
        Items = await query.OrderByDescending(x => x.OccurredAt).Take(100)
            .Select(x => new ArchiveRow(
                x.OriginalActivityLogId,
                x.ActionKey,
                x.Description,
                x.EntityType,
                x.EntityId,
                x.OccurredAt,
                x.ArchivedAtUtc,
                db.Users.Where(u => u.Id == x.UserId).Select(u => u.DisplayName).FirstOrDefault() ?? "Unknown user"))
            .ToListAsync(cancellationToken);
        return Page();
    }
}
