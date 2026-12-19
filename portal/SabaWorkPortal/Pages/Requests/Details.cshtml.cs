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
    [BindProperty]
    public string Note { get; set; } = "";
    public string? Feedback { get; private set; }
    public sealed record HistoryRow(string Description, DateTime At);

    public async Task<IActionResult> OnGetAsync(string? code)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40) return NotFound();
        await LoadTicketAsync(code, userId);
        if (Ticket is null) return NotFound();
        Feedback = TempData["RequestNoteFeedback"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAddNoteAsync(string? code)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40) return NotFound();

        var ticket = await db.ServiceRequests.FirstOrDefaultAsync(t => t.TicketCode == code && t.RequesterId == userId);
        if (ticket is null) return NotFound();
        var note = (Note ?? "").Trim();
        if (note.Length < 5 || note.Length > 1000)
        {
            TempData["RequestNoteFeedback"] = "یادداشت باید بین ۵ تا ۱۰۰۰ نویسه باشد.";
            return RedirectToPage("/Requests/Details", new { code });
        }
        if (ticket.Status is TicketStatus.حل_شده or TicketStatus.بسته)
        {
            TempData["RequestNoteFeedback"] = "برای درخواست بسته‌شده امکان ثبت یادداشت جدید وجود ندارد.";
            return RedirectToPage("/Requests/Details", new { code });
        }

        var now = DateTime.UtcNow;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = userId,
            ActionKey = "request.user.note",
            EntityType = "ServiceRequest",
            EntityId = ticket.TicketCode,
            Description = note,
            OccurredAt = now
        });

        // Notify the assigned technician only while their IT membership in this
        // exact company remains active; otherwise notify the active tenant IT team.
        var activeItMembers = db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == ticket.CompanyId && m.IsActive
                && (m.Role == "Technician" || m.Role == "CompanyAdmin"));

        var assignedMemberIsActive = !string.IsNullOrWhiteSpace(ticket.AssignedTechnicianId)
            && await activeItMembers.AnyAsync(m => m.UserId == ticket.AssignedTechnicianId);

        var recipientIds = assignedMemberIsActive
            ? new List<string> { ticket.AssignedTechnicianId! }
            : await activeItMembers.Select(m => m.UserId).Distinct().ToListAsync();
        foreach (var recipientId in recipientIds.Where(id => id != userId))
        {
            db.Notifications.Add(new PortalNotification
            {
                UserId = recipientId,
                Title = "یادداشت جدید برای درخواست IT",
                Message = $"در درخواست {ticket.TicketCode} یادداشت تکمیلی ثبت شد.",
                Link = $"/Technician/Index?Search={Uri.EscapeDataString(ticket.TicketCode)}",
                CreatedAt = now
            });
        }
        await db.SaveChangesAsync();
        TempData["RequestNoteFeedback"] = "یادداشت شما ثبت شد.";
        return RedirectToPage("/Requests/Details", new { code });
    }

    private async Task LoadTicketAsync(string code, string userId)
    {
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;

        var membershipRole = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId.Value && m.UserId == userId && m.IsActive)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();
        var canViewCompanyRequests = User.IsInRole("SuperAdmin") || membershipRole == "CompanyAdmin";

        var requestQuery = db.ServiceRequests.AsNoTracking()
            .Where(t => t.CompanyId == companyId.Value && t.TicketCode == code);
        if (!canViewCompanyRequests)
            requestQuery = requestQuery.Where(t => t.RequesterId == userId || t.AssignedTechnicianId == userId);

        Ticket = await requestQuery.FirstOrDefaultAsync();
        if (Ticket is null) return;
        if (!string.IsNullOrWhiteSpace(Ticket.AssignedTechnicianId))
            TechnicianName = await db.Users.AsNoTracking()
                .Where(u => u.Id == Ticket.AssignedTechnicianId)
                .Select(u => u.DisplayName).FirstOrDefaultAsync();
        // The request itself is already scoped to its owner and active company.
        // Show operational events authored by technicians/admins as well as the requester,
        // while keeping the event set restricted to this exact request.
        History = await db.ActivityLogs.AsNoTracking()
            .Where(a => a.EntityType == "ServiceRequest" && a.EntityId == Ticket.TicketCode
                && (a.ActionKey == "request.status.updated"
                    || a.ActionKey == "request.priority.updated"
                    || a.ActionKey == "request.assigned"
                    || a.ActionKey == "request.reassigned"
                    || a.ActionKey == "request.user.note"
                    || a.ActionKey == "ticket.status.changed"
                    || a.ActionKey == "ticket.priority.changed"
                    || a.ActionKey == "ticket.assigned"
                    || a.ActionKey == "ticket.technician.response"))
            .OrderByDescending(a => a.OccurredAt).Take(50)
            .Select(a => new HistoryRow(a.Description, a.OccurredAt))
            .ToListAsync();
    }
}
