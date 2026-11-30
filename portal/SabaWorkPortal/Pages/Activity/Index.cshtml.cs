using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Activity;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record ActivityRow(string ActionKey, string Description, string? EntityType, string? EntityId, DateTime OccurredAt);
    public IReadOnlyList<ActivityRow> Items { get; private set; } = [];
    public int TotalMatching { get; private set; }
    public int SecurityEvents { get; private set; }
    public int RequestEvents { get; private set; }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;
        var isActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive);
        if (!isActiveMember) return;

        var baseQuery = db.ActivityLogs.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId);
        SecurityEvents = await baseQuery.CountAsync(x => x.ActionKey.Contains("security") || x.ActionKey.Contains("login"));
        RequestEvents = await baseQuery.CountAsync(x => x.EntityType == "ServiceRequest");
        var query = baseQuery;
        if (Category == "requests") query = query.Where(x => x.EntityType == "ServiceRequest");
        else if (Category == "security") query = query.Where(x => x.ActionKey.Contains("security") || x.ActionKey.Contains("login"));
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(x => x.Description.Contains(term) || (x.EntityId != null && x.EntityId.Contains(term)) || x.ActionKey.Contains(term));
        }
        TotalMatching = await query.CountAsync();
        Items = await query.OrderByDescending(x => x.OccurredAt).Take(100)
            .Select(x => new ActivityRow(x.ActionKey, x.Description, x.EntityType, x.EntityId, x.OccurredAt))
            .ToListAsync();
    }
}