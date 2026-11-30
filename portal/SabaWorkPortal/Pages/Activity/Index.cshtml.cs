using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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
    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        Items = await db.ActivityLogs.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.OccurredAt).Take(100)
            .Select(x => new ActivityRow(x.ActionKey, x.Description, x.EntityType, x.EntityId, x.OccurredAt))
            .ToListAsync();
    }
}