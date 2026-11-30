using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Requests;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record RequestRow(string TicketCode, string Subject, string Category, TicketPriority Priority, TicketStatus Status, DateTime CreatedAt);
    public IReadOnlyList<RequestRow> Requests { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public TicketStatus? StatusFilter { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        Requests = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.RequesterId == userId)
            .Where(x => !StatusFilter.HasValue || x.Status == StatusFilter.Value)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .Select(x => new RequestRow(x.TicketCode, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAt))
            .ToListAsync();
    }
}
