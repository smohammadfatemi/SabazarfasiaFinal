using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Technician;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record TicketRow(int Id, string TicketCode, string Subject, string RequesterId, string RequesterName, string Department, TicketPriority Priority, TicketStatus Status, string? AssignedTechnicianId, DateTime CreatedAt);
    public IReadOnlyList<TicketRow> Tickets { get; private set; } = [];
    public string? Message { get; private set; }

    private async Task<bool> CanOperateAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return false;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(m =>
            m.UserId == userId && m.CompanyId == companyId && m.IsActive && (m.Role == "Technician" || m.Role == "CompanyAdmin"))
            || User.IsInRole("SuperAdmin");
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanOperateAsync()) return Forbid();
        Tickets = await (from t in db.ServiceRequests.AsNoTracking()
                        join u in db.Users.AsNoTracking() on t.RequesterId equals u.Id
                        orderby t.Status == TicketStatus.بسته ? 1 : 0, t.CreatedAt
                        select new TicketRow(t.Id, t.TicketCode, t.Subject, t.RequesterId,
                            u.DisplayName, t.Department, t.Priority, t.Status, t.AssignedTechnicianId, t.CreatedAt))
                        .Take(200).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, TicketStatus status, string? note)
    {
        if (!await CanOperateAsync()) return Forbid();
        if (!Enum.IsDefined(status)) return BadRequest();
        if (note?.Length > 300) return BadRequest();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ticket = await db.ServiceRequests.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        var previous = ticket.Status;
        if (previous == status) return RedirectToPage();
        ticket.Status = status;
        if (status == TicketStatus.حل_شده || status == TicketStatus.بسته) ticket.ClosedAt = DateTime.UtcNow;
        else ticket.ClosedAt = null;
        if (string.IsNullOrWhiteSpace(ticket.AssignedTechnicianId)) ticket.AssignedTechnicianId = userId;
        var statusLabel = status.ToString().Replace('_',' ');
        var noteText = string.IsNullOrWhiteSpace(note) ? "" : " یادداشت: " + note.Trim();
        db.Notifications.Add(new PortalNotification {
            UserId = ticket.RequesterId,
            Title = "تغییر وضعیت درخواست فناوری اطلاعات",
            Message = $"درخواست {ticket.TicketCode} اکنون «{statusLabel}» است.{noteText}",
            Link = "/Requests",
            CreatedAt = DateTime.UtcNow
        });
        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = userId ?? "",
            ActionKey = "ticket.status.changed",
            Description = $"وضعیت درخواست {ticket.TicketCode} از «{previous}» به «{status}» تغییر یافت.",
            EntityType = "ServiceRequest", EntityId = ticket.TicketCode, OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}