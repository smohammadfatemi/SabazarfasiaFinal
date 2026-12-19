using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public sealed class TaskDeskModel(PortalDbContext db) : PageModel
{
    private static readonly string[] Statuses = ["برای انجام", "در حال انجام", "در انتظار", "بازبینی", "تکمیل‌شده"];
    public sealed record TaskRow(int Id, int ProjectId, string ProjectName, string Title, string Description,
        string AssigneeId, string AssigneeName, DateTime? DueAt, string Status, TicketPriority Priority);
    public IReadOnlyList<TaskRow> Tasks { get; private set; } = [];
    public int OverdueCount { get; private set; }
    public int DueTodayCount { get; private set; }
    public int OpenCount { get; private set; }
    public int CompletedCount { get; private set; }
    public bool CanViewAll { get; private set; }
    public string Filter { get; private set; } = "all";
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> GetActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is null) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.UserId == UserId && x.CompanyId == db.CurrentCompanyId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetAsync(string? filter = "all", string? notice = null, string? error = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var role = await GetActiveRoleAsync();
        CanViewAll = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        Filter = filter is "overdue" or "today" or "open" or "completed" ? filter : "all";
        Notice = notice == "updated" ? "وضعیت وظیفه به‌روزرسانی شد." : null;
        Error = error switch { "invalid" => "وضعیت انتخاب‌شده معتبر نیست.", "forbidden" => "اجازه تغییر این وظیفه را ندارید.", "notfound" => "وظیفه پیدا نشد.", _ => null };

        var now = DateTime.UtcNow;
        var baseQuery = db.ProjectTasks.AsNoTracking();
        if (!CanViewAll) baseQuery = baseQuery.Where(x => x.AssigneeId == UserId);
        OpenCount = await baseQuery.CountAsync(x => x.Status != "تکمیل‌شده");
        CompletedCount = await baseQuery.CountAsync(x => x.Status == "تکمیل‌شده");
        OverdueCount = await baseQuery.CountAsync(x => x.Status != "تکمیل‌شده" && x.DueAt != null && x.DueAt < now);
        DueTodayCount = await baseQuery.CountAsync(x => x.Status != "تکمیل‌شده" && x.DueAt >= now.Date && x.DueAt < now.Date.AddDays(1));

        var query = from task in baseQuery
                    join project in db.Projects.AsNoTracking()
                        on new { task.CompanyId, ProjectId = task.ProjectId }
                        equals new { project.CompanyId, ProjectId = project.Id }
                    join user in db.Users.AsNoTracking() on task.AssigneeId equals user.Id into assignees
                    from assignee in assignees.DefaultIfEmpty()
                    select new { Task = task, Project = project, Assignee = assignee };
        query = Filter switch
        {
            "overdue" => query.Where(x => x.Task.DueAt != null && x.Task.DueAt < now && x.Task.Status != "تکمیل‌شده"),
            "today" => query.Where(x => x.Task.DueAt >= now.Date && x.Task.DueAt < now.Date.AddDays(1) && x.Task.Status != "تکمیل‌شده"),
            "open" => query.Where(x => x.Task.Status != "تکمیل‌شده"),
            "completed" => query.Where(x => x.Task.Status == "تکمیل‌شده"),
            _ => query
        };
        Tasks = await query.OrderBy(x => x.Task.Status == "تکمیل‌شده")
            .ThenBy(x => x.Task.DueAt == null)
            .ThenBy(x => x.Task.DueAt)
            .ThenByDescending(x => x.Task.Priority)
            .Take(500)
            .Select(x => new TaskRow(x.Task.Id, x.Project.Id, x.Project.Name, x.Task.Title, x.Task.Description,
                x.Task.AssigneeId, x.Assignee == null ? "تخصیص‌نیافته" :
                    (string.IsNullOrWhiteSpace(x.Assignee.DisplayName) ? (x.Assignee.UserName ?? "کاربر") : x.Assignee.DisplayName),
                x.Task.DueAt, x.Task.Status, x.Task.Priority))
            .ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(int id, string status)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!Statuses.Contains(status, StringComparer.Ordinal))
            return RedirectToPage(new { error = "invalid" });
        var task = await db.ProjectTasks.SingleOrDefaultAsync(x => x.Id == id);
        if (task is null) return RedirectToPage(new { error = "notfound" });
        var role = await GetActiveRoleAsync();
        var canManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        if (!canManage && task.AssigneeId != UserId)
            return RedirectToPage(new { error = "forbidden" });
        task.Status = status;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "project.task.status-changed",
            Description = $"وضعیت وظیفه «{task.Title}» به «{status}» تغییر کرد.",
            EntityType = "ProjectTask", EntityId = task.Id.ToString(), OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "updated" });
    }
}
