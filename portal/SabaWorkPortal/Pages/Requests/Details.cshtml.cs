using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Requests;

[Authorize]
public class DetailsModel(PortalDbContext db) : PageModel
{
    public ServiceRequest? Ticket { get; private set; }
    public string? TechnicianName { get; private set; }
    public IReadOnlyList<HistoryRow> History { get; private set; } = [];
    public sealed record HistoryRow(string Description, DateTime At);

    public async Task<IActionResult> OnGetAsync(string? code)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40) return NotFound();

        Ticket = await db.ServiceRequests.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TicketCode == code && t.RequesterId == userId);
        if (Ticket is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(Ticket.AssignedTechnicianId))
            TechnicianName = await db.Users.AsNoTracking()
                .Where(u => u.Id == Ticket.AssignedTechnicianId)
                .Select(u => u.DisplayName).FirstOrDefaultAsync();

        History = await db.ActivityLogs.AsNoTracking()
            .Where(a => a.EntityType == "ServiceRequest" && a.EntityId == Ticket.TicketCode
                && a.UserId == userId && a.ActionKey == "request.status.updated")
            .OrderByDescending(a => a.OccurredAt).Take(50)
            .Select(a => new HistoryRow(a.Description, a.OccurredAt))
            .ToListAsync();
        return Page();
    }
}
