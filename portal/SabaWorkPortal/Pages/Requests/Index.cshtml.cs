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
    private const int PageSize = 20;

    public sealed record RequestRow(string TicketCode, string Subject, string Category, TicketPriority Priority, TicketStatus Status, DateTime CreatedAt);
    public IReadOnlyList<RequestRow> Requests { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public TicketStatus? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    public int TotalCount { get; private set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;

        Search = (Search ?? string.Empty).Trim();
        if (Search.Length > 80) Search = Search[..80];
        PageNumber = Math.Max(1, PageNumber);

        var query = db.ServiceRequests.AsNoTracking()
            .Where(x => x.RequesterId == userId)
            .Where(x => !StatusFilter.HasValue || x.Status == StatusFilter.Value);

        if (!string.IsNullOrEmpty(Search))
        {
            query = query.Where(x => x.TicketCode.Contains(Search)
                || x.Subject.Contains(Search)
                || x.Category.Contains(Search));
        }

        TotalCount = await query.CountAsync();
        PageNumber = Math.Min(PageNumber, Math.Max(1, TotalPages));

        Requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new RequestRow(x.TicketCode, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAt))
            .ToListAsync();
    }
}
