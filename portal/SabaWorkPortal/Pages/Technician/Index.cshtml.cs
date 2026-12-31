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
    public sealed record TicketRow(int Id, string TicketCode, string Subject, string RequesterId, string RequesterName, string Department, TicketPriority Priority, TicketStatus Status, string? AssignedTechnicianId, DateTime CreatedAt, int WaitingDays);
    public IReadOnlyList<TicketRow> Tickets { get; private set; } = [];
    public int OpenCount { get; private set; }
    public int UnassignedCount { get; private set; }
    public int UrgentOpenCount { get; private set; }
    public int OlderThanThreeDaysCount { get; private set; }
    public int ResolvedLast30Days { get; private set; }
    public double? AverageResolutionHours { get; private set; }
    public IReadOnlyList<AssigneeRow> Technicians { get; private set; } = [];
    public sealed record AssigneeRow(string Id, string Name);
    public string? Message { get; private set; }
    [BindProperty(SupportsGet = true)] public TicketStatus? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public TicketPriority? PriorityFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public bool AssignedToMe { get; set; }
    [BindProperty(SupportsGet = true)] public int? WaitingDaysFilter { get; set; }
    [BindProperty(SupportsGet = true)] public bool UnassignedOnly { get; set; }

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
        var companyId = db.CurrentCompanyId;
        if (companyId is not null)
        {
            var ids = await db.CompanyMemberships.AsNoTracking().Where(m => m.CompanyId == companyId && m.IsActive && (m.Role == "Technician" || m.Role == "CompanyAdmin")).Select(m => m.UserId).Distinct().ToListAsync();
            Technicians = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).OrderBy(u => u.DisplayName).Select(u => new AssigneeRow(u.Id, u.DisplayName)).ToListAsync();
        }
        if (StatusFilter.HasValue && !Enum.IsDefined(StatusFilter.Value)) StatusFilter = null;
        if (PriorityFilter.HasValue && !Enum.IsDefined(PriorityFilter.Value)) PriorityFilter = null;
        var now = DateTime.UtcNow;
        var openTickets = db.ServiceRequests.AsNoTracking()
            .Where(t => t.Status != TicketStatus.حل_شده && t.Status != TicketStatus.بسته);
        OpenCount = await openTickets.CountAsync();
        UnassignedCount = await openTickets.CountAsync(t => t.AssignedTechnicianId == null || t.AssignedTechnicianId == "");
        UrgentOpenCount = await openTickets.CountAsync(t => t.Priority == TicketPriority.فوری);
        OlderThanThreeDaysCount = await openTickets.CountAsync(t => t.CreatedAt <= now.AddDays(-3));
        var resolvedSince = now.AddDays(-30);
        var recentlyResolved = db.ServiceRequests.AsNoTracking()
            .Where(t => (t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته)
                && t.ClosedAt != null && t.ClosedAt >= resolvedSince);
        ResolvedLast30Days = await recentlyResolved.CountAsync();
        var resolutionSeconds = recentlyResolved.Select(t =>
            (double)EF.Functions.DateDiffSecond(t.CreatedAt, t.ClosedAt!.Value));
        AverageResolutionHours = ResolvedLast30Days == 0
            ? null
            : await resolutionSeconds.AverageAsync() / 3600d;

        var query = from t in db.ServiceRequests.AsNoTracking()
                    join u in db.Users.AsNoTracking() on t.RequesterId equals u.Id
                    select new { Ticket = t, Requester = u };
        if (StatusFilter.HasValue) query = query.Where(x => x.Ticket.Status == StatusFilter.Value);
        if (AssignedToMe && !string.IsNullOrWhiteSpace(User.FindFirstValue(ClaimTypes.NameIdentifier)))
            query = query.Where(x => x.Ticket.AssignedTechnicianId == User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (UnassignedOnly)
            query = query.Where(x => x.Ticket.AssignedTechnicianId == null || x.Ticket.AssignedTechnicianId == "");
        if (PriorityFilter.HasValue) query = query.Where(x => x.Ticket.Priority == PriorityFilter.Value);
        if (WaitingDaysFilter.HasValue && WaitingDaysFilter.Value > 0)
            query = query.Where(x => EF.Functions.DateDiffDay(x.Ticket.CreatedAt, DateTime.UtcNow) >= WaitingDaysFilter.Value);
        if (WaitingDaysFilter.HasValue && WaitingDaysFilter.Value < 0)
            query = query.Where(x => EF.Functions.DateDiffDay(x.Ticket.CreatedAt, DateTime.UtcNow) <= Math.Abs(WaitingDaysFilter.Value));
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(x => x.Ticket.TicketCode.Contains(term) || x.Ticket.Subject.Contains(term)
                || x.Requester.DisplayName.Contains(term) || x.Ticket.Department.Contains(term));
        }
        Tickets = await query
            .OrderBy(x => x.Ticket.Status != TicketStatus.حل_شده && x.Ticket.Status != TicketStatus.بسته ? 0 : 1)
            .ThenByDescending(x => x.Ticket.Priority)
            .ThenBy(x => x.Ticket.CreatedAt)
            .Select(x => new TicketRow(x.Ticket.Id, x.Ticket.TicketCode, x.Ticket.Subject, x.Ticket.RequesterId,
                x.Requester.DisplayName, x.Ticket.Department, x.Ticket.Priority, x.Ticket.Status,
                x.Ticket.AssignedTechnicianId, x.Ticket.CreatedAt,
                EF.Functions.DateDiffDay(x.Ticket.CreatedAt, DateTime.UtcNow)))
            .Take(200)
            .ToListAsync();
        return Page();
    }


    public async Task<IActionResult> OnPostAssignAsync(int id, string? technicianId)
    {
        if (!await CanOperateAsync()) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return Forbid();
        var ticket = await db.ServiceRequests.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        if (string.IsNullOrWhiteSpace(technicianId)) return BadRequest();

        var operatorRole = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var isCompanyAdmin = operatorRole == "CompanyAdmin";
        var isTechnician = operatorRole == "Technician";
        if (!isSuperAdmin && !isCompanyAdmin && !isTechnician) return Forbid();

        // Technicians may only claim an unassigned ticket for themselves or keep
        // their own assignment; reassignment between colleagues is an admin action.
        if (!isSuperAdmin && !isCompanyAdmin
            && (technicianId != userId
                || (!string.IsNullOrWhiteSpace(ticket.AssignedTechnicianId)
                    && ticket.AssignedTechnicianId != userId)))
            return Forbid();

        var valid = await db.CompanyMemberships.AsNoTracking().AnyAsync(m => m.CompanyId == companyId && m.UserId == technicianId && m.IsActive && (m.Role == "Technician" || m.Role == "CompanyAdmin"));
        if (!valid) return Forbid();
        if (ticket.AssignedTechnicianId == technicianId) return RedirectToPage();
        var previousTechnicianId = ticket.AssignedTechnicianId;
        var previousTechnicianName = string.IsNullOrWhiteSpace(previousTechnicianId)
            ? "بدون مسئول"
            : await db.Users.AsNoTracking().Where(u => u.Id == previousTechnicianId)
                .Select(u => u.DisplayName).FirstOrDefaultAsync() ?? "کارشناس قبلی";
        ticket.AssignedTechnicianId = technicianId;
        var techName = await db.Users.AsNoTracking().Where(u => u.Id == technicianId).Select(u => u.DisplayName).FirstOrDefaultAsync() ?? "کارشناس";
        db.Notifications.Add(new PortalNotification { UserId = technicianId, Title = "درخواست به شما ارجاع شد", Message = $"درخواست {ticket.TicketCode} به شما ارجاع شده است: {ticket.Subject}", Link = $"/Technician/Index?Search={Uri.EscapeDataString(ticket.TicketCode)}", CreatedAt = DateTime.UtcNow });
        var assignedAt = DateTime.UtcNow;
        var assignmentDescription = $"مسئول درخواست {ticket.TicketCode} از «{previousTechnicianName}» به «{techName}» تغییر کرد.";
        db.ActivityLogs.Add(new PortalActivityLog { UserId = userId, ActionKey = "ticket.assigned", Description = assignmentDescription, EntityType = "ServiceRequest", EntityId = ticket.TicketCode, OccurredAt = assignedAt });
        if (ticket.RequesterId != userId)
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = ticket.RequesterId,
                ActionKey = string.IsNullOrWhiteSpace(previousTechnicianId) ? "request.assigned" : "request.reassigned",
                Description = assignmentDescription,
                EntityType = "ServiceRequest",
                EntityId = ticket.TicketCode,
                OccurredAt = assignedAt
            });
        if (ticket.RequesterId != technicianId)
            db.Notifications.Add(new PortalNotification { UserId = ticket.RequesterId, Title = "کارشناس درخواست شما مشخص شد", Message = $"درخواست {ticket.TicketCode} به کارشناس «{techName}» ارجاع شد.", Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}", CreatedAt = assignedAt });
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, TicketStatus status, TicketPriority? priority, string? note)
    {
        if (!await CanOperateAsync()) return Forbid();
        if (!Enum.IsDefined(status) || (priority.HasValue && !Enum.IsDefined(priority.Value))) return BadRequest();
        if (note?.Length > 300) return BadRequest();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return Forbid();

        var operatorRole = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var isCompanyAdmin = operatorRole == "CompanyAdmin";
        var isTechnician = operatorRole == "Technician";
        if (!isSuperAdmin && !isCompanyAdmin && !isTechnician) return Forbid();

        var ticket = await db.ServiceRequests.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        if (!isSuperAdmin && !isCompanyAdmin
            && !string.IsNullOrWhiteSpace(ticket.AssignedTechnicianId)
            && ticket.AssignedTechnicianId != userId)
            return Forbid();

        var previousStatus = ticket.Status;
        var previousPriority = ticket.Priority;
        var statusChanged = previousStatus != status;
        var priorityChanged = priority.HasValue && previousPriority != priority.Value;
        var responseNote = note?.Trim();
        var hasResponseNote = !string.IsNullOrWhiteSpace(responseNote);
        if (!statusChanged && !priorityChanged && !hasResponseNote) return RedirectToPage();

        var now = DateTime.UtcNow;
        // Claim an unassigned ticket only when a technician changes its status.
        if (statusChanged && string.IsNullOrWhiteSpace(ticket.AssignedTechnicianId))
        {
            ticket.AssignedTechnicianId = userId;
            var technicianName = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.DisplayName)
                .FirstOrDefaultAsync() ?? "کارشناس";
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = userId,
                ActionKey = "ticket.assigned",
                Description = $"کارشناس «{technicianName}» درخواست {ticket.TicketCode} را برای پیگیری پذیرفت.",
                EntityType = "ServiceRequest",
                EntityId = ticket.TicketCode,
                OccurredAt = now
            });
            if (ticket.RequesterId != userId)
            {
                db.ActivityLogs.Add(new PortalActivityLog
                {
                    UserId = ticket.RequesterId,
                    ActionKey = "request.assigned",
                    Description = $"درخواست شما برای پیگیری به کارشناس «{technicianName}» واگذار شد.",
                    EntityType = "ServiceRequest",
                    EntityId = ticket.TicketCode,
                    OccurredAt = now
                });
                db.Notifications.Add(new PortalNotification
                {
                    UserId = ticket.RequesterId,
                    Title = "کارشناس درخواست شما مشخص شد",
                    Message = $"درخواست {ticket.TicketCode} توسط کارشناس «{technicianName}» پذیرفته شد.",
                    Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}",
                    CreatedAt = now
                });
            }
        }

        if (hasResponseNote)
        {
            // A first-response timestamp is derived from this explicit technician
            // response event, never from assignment or an administrative status change.
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = userId,
                ActionKey = "ticket.technician.response",
                Description = responseNote!,
                EntityType = "ServiceRequest",
                EntityId = ticket.TicketCode,
                OccurredAt = now
            });
            if (ticket.RequesterId != userId)
            {
                db.Notifications.Add(new PortalNotification
                {
                    UserId = ticket.RequesterId,
                    Title = "پاسخ کارشناس به درخواست شما",
                    Message = $"برای درخواست {ticket.TicketCode}: {responseNote}",
                    Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}",
                    CreatedAt = now
                });
            }
        }

        if (statusChanged)
        {
            ticket.Status = status;
            if (status == TicketStatus.حل_شده || status == TicketStatus.بسته) ticket.ClosedAt = now;
            else ticket.ClosedAt = null;
            var statusLabel = status.ToString().Replace('_', ' ');
            var noteText = string.IsNullOrWhiteSpace(note) ? "" : " یادداشت: " + note.Trim();
            db.Notifications.Add(new PortalNotification
            {
                UserId = ticket.RequesterId,
                Title = "تغییر وضعیت درخواست فناوری اطلاعات",
                Message = $"درخواست {ticket.TicketCode} اکنون «{statusLabel}» است.{noteText}",
                Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}",
                CreatedAt = now
            });
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = userId,
                ActionKey = "ticket.status.changed",
                PreviousValue = previousStatus.ToString(),
                NewValue = status.ToString(),
                Description = $"وضعیت درخواست {ticket.TicketCode} از «{previousStatus}» به «{status}» تغییر یافت.",
                EntityType = "ServiceRequest",
                EntityId = ticket.TicketCode,
                OccurredAt = now
            });
            if (ticket.RequesterId != userId)
            {
                db.ActivityLogs.Add(new PortalActivityLog
                {
                    UserId = ticket.RequesterId,
                    ActionKey = "request.status.updated",
                    PreviousValue = previousStatus.ToString(),
                    NewValue = status.ToString(),
                    Description = $"وضعیت درخواست شما {ticket.TicketCode} از «{previousStatus}» به «{status}» تغییر یافت.",
                    EntityType = "ServiceRequest",
                    EntityId = ticket.TicketCode,
                    OccurredAt = now
                });
            }
        }

        if (priorityChanged && priority.HasValue)
        {
            ticket.Priority = priority.Value;
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = userId,
                ActionKey = "ticket.priority.changed",
                PreviousValue = previousPriority.ToString(),
                NewValue = priority.Value.ToString(),
                Description = $"اولویت درخواست {ticket.TicketCode} از «{previousPriority}» به «{priority.Value}» تغییر یافت.",
                EntityType = "ServiceRequest",
                EntityId = ticket.TicketCode,
                OccurredAt = now
            });
            if (ticket.RequesterId != userId)
            {
                db.ActivityLogs.Add(new PortalActivityLog
                {
                    UserId = ticket.RequesterId,
                    ActionKey = "request.priority.updated",
                    PreviousValue = previousPriority.ToString(),
                    NewValue = priority.Value.ToString(),
                    Description = $"اولویت درخواست شما از «{previousPriority}» به «{priority.Value}» تغییر یافت.",
                    EntityType = "ServiceRequest",
                    EntityId = ticket.TicketCode,
                    OccurredAt = now
                });
                db.Notifications.Add(new PortalNotification
                {
                    UserId = ticket.RequesterId,
                    Title = "اولویت درخواست شما تغییر کرد",
                    Message = $"اولویت درخواست {ticket.TicketCode} به «{priority.Value}» تغییر یافت.",
                    Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}",
                    CreatedAt = now
                });
            }
        }

        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}
