using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages;

public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public bool IsAuthenticated { get; private set; }
    public bool HasCompany { get; private set; }
    public bool CanSeeTeamQueue { get; private set; }
    public string DisplayName { get; private set; } = "همکار گرامی";
    public string CompanyName { get; private set; } = "";
    public int OpenRequests { get; private set; }
    public int UrgentRequests { get; private set; }
    public int MyOpenRequests { get; private set; }
    public int ActiveProjects { get; private set; }
    public int MyPendingTasks { get; private set; }
    public int UnreadNotifications { get; private set; }
    public int UnreadMessages { get; private set; }
    public IReadOnlyList<RequestItem> RecentRequests { get; private set; } = [];
    public IReadOnlyList<ProjectItem> Projects { get; private set; } = [];
    public IReadOnlyList<TaskItem> DueTasks { get; private set; } = [];

    public sealed record RequestItem(string Code, string Subject, TicketPriority Priority, TicketStatus Status, DateTime CreatedAt);
    public sealed record ProjectItem(int Id, string Name, int Progress, string Status);
    public sealed record TaskItem(string Title, string ProjectName, DateTime? DueAt, string Status, TicketPriority Priority);

    public async Task OnGetAsync()
    {
        IsAuthenticated = User.Identity?.IsAuthenticated == true;
        if (!IsAuthenticated) return;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        DisplayName = await db.Users.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => u.DisplayName).FirstOrDefaultAsync() ?? User.Identity?.Name ?? "همکار گرامی";

        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;
        HasCompany = true;
        CompanyName = await db.Companies.AsNoTracking().Where(c => c.Id == companyId.Value)
            .Select(c => c.Name).FirstOrDefaultAsync() ?? "شرکت فعال";

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId.Value && m.UserId == userId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
        CanSeeTeamQueue = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";

        var requests = db.ServiceRequests.AsNoTracking();
        var visibleRequests = CanSeeTeamQueue ? requests : requests.Where(x => x.RequesterId == userId);
        OpenRequests = await visibleRequests.CountAsync(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);
        UrgentRequests = await visibleRequests.CountAsync(x => x.Priority == TicketPriority.فوری
            && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);
        MyOpenRequests = await requests.CountAsync(x => x.RequesterId == userId
            && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);

        ActiveProjects = await db.Projects.AsNoTracking().CountAsync(p => p.Status != "تکمیل‌شده" && p.Status != "لغو‌شده");
        MyPendingTasks = await db.ProjectTasks.AsNoTracking().CountAsync(t => t.AssigneeId == userId
            && t.Status != "انجام‌شده" && t.Status != "تکمیل‌شده");
        UnreadNotifications = await db.Notifications.AsNoTracking().CountAsync(n => n.UserId == userId && n.ReadAt == null);
        UnreadMessages = await db.DirectMessages.AsNoTracking().CountAsync(m => m.RecipientId == userId && m.ReadAt == null);

        RecentRequests = await visibleRequests.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(6).Select(x => new RequestItem(x.TicketCode, x.Subject, x.Priority, x.Status, x.CreatedAt)).ToListAsync();
        Projects = await db.Projects.AsNoTracking().OrderByDescending(p => p.ProgressPercent)
            .ThenBy(p => p.Name).Take(5)
            .Select(p => new ProjectItem(p.Id, p.Name, p.ProgressPercent, p.Status)).ToListAsync();
        DueTasks = await db.ProjectTasks.AsNoTracking()
            .Where(t => t.AssigneeId == userId && t.Status != "انجام‌شده" && t.Status != "تکمیل‌شده")
            .OrderBy(t => t.DueAt == null).ThenBy(t => t.DueAt).Take(5)
            .Select(t => new TaskItem(t.Title, t.Project!.Name, t.DueAt, t.Status, t.Priority)).ToListAsync();
    }
}
