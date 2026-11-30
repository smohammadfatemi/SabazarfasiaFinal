using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public sealed class ReportModel(PortalDbContext db) : PageModel
{
    public sealed record ProjectReportRow(string Name, string Owner, string Status, int Progress,
        int TaskCount, int CompletedCount, int InProgressCount, int WaitingCount,
        int OverdueCount, bool IsProjectOverdue, DateTime? DueAt);
    public sealed record MemberLoadRow(string Name, int TeamProjects, int Assigned, int InProgress,
        int Waiting, int Overdue, int Completed);

    public IReadOnlyList<ProjectReportRow> Projects { get; private set; } = [];
    public IReadOnlyList<MemberLoadRow> MemberLoads { get; private set; } = [];
    public int ProjectCount { get; private set; }
    public int ActiveProjectCount { get; private set; }
    public int OverdueProjectCount { get; private set; }
    public int TaskCount { get; private set; }
    public int OverdueTaskCount { get; private set; }
    public int CompletedTaskCount { get; private set; }
    public int InProgressTaskCount { get; private set; }
    public int WaitingTaskCount { get; private set; }
    public int OverallProgress { get; private set; }
    public bool ProjectLimitReached { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return Forbid();

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
        if (role is null) return Forbid();
        if (!User.IsInRole("SuperAdmin") && role is not ("CompanyAdmin" or "Technician")) return Forbid();

        var projects = await db.Projects.AsNoTracking()
            .OrderBy(p => p.DateEnd ?? DateTime.MaxValue)
            .ThenBy(p => p.Name)
            .Take(251)
            .ToListAsync();
        ProjectLimitReached = projects.Count > 250;
        if (ProjectLimitReached) projects = projects.Take(250).ToList();

        var projectIds = projects.Select(p => p.Id).ToList();
        var tasks = await db.ProjectTasks.AsNoTracking()
            .Where(t => projectIds.Contains(t.ProjectId))
            .ToListAsync();
        var teamMemberships = await db.ProjectMembers.AsNoTracking()
            .Where(m => projectIds.Contains(m.ProjectId))
            .ToListAsync();

        var today = DateTime.Today;
        static bool IsOverdue(DateTime? dueAt, string status, DateTime date)
            => status != "تکمیل‌شده" && dueAt.HasValue && dueAt.Value.Date < date;

        ProjectCount = projects.Count;
        ActiveProjectCount = projects.Count(p => p.Status != "تکمیل‌شده");
        OverdueProjectCount = projects.Count(p => p.Status != "تکمیل‌شده" && p.DateEnd.HasValue && p.DateEnd.Value.Date < today);
        TaskCount = tasks.Count;
        CompletedTaskCount = tasks.Count(t => t.Status == "تکمیل‌شده");
        InProgressTaskCount = tasks.Count(t => t.Status == "در حال انجام");
        WaitingTaskCount = tasks.Count(t => t.Status is "در انتظار" or "بازبینی");
        OverdueTaskCount = tasks.Count(t => IsOverdue(t.DueAt, t.Status, today));
        OverallProgress = TaskCount == 0 ? 0 : (int)Math.Round(CompletedTaskCount * 100.0 / TaskCount);

        var memberIds = projects.Select(p => p.OwnerId)
            .Concat(teamMemberships.Select(m => m.UserId))
            .Concat(tasks.Select(t => t.AssigneeId))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => memberIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        var teamProjectCounts = teamMemberships.GroupBy(m => m.UserId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.ProjectId).Distinct().Count());

        Projects = projects.Select(p =>
        {
            var projectTasks = tasks.Where(t => t.ProjectId == p.Id).ToList();
            return new ProjectReportRow(
                p.Name,
                names.GetValueOrDefault(p.OwnerId, "کاربر نامشخص"),
                p.Status,
                p.ProgressPercent,
                projectTasks.Count,
                projectTasks.Count(t => t.Status == "تکمیل‌شده"),
                projectTasks.Count(t => t.Status == "در حال انجام"),
                projectTasks.Count(t => t.Status is "در انتظار" or "بازبینی"),
                projectTasks.Count(t => IsOverdue(t.DueAt, t.Status, today)),
                p.Status != "تکمیل‌شده" && p.DateEnd.HasValue && p.DateEnd.Value.Date < today,
                p.DateEnd);
        }).ToList();

        var tasksByMember = tasks.GroupBy(t => t.AssigneeId)
            .ToDictionary(g => g.Key, g => g.ToList());
        MemberLoads = memberIds.Select(id =>
        {
            tasksByMember.TryGetValue(id, out var assigned);
            assigned ??= [];
            return new MemberLoadRow(
                names.GetValueOrDefault(id, "کاربر نامشخص"),
                teamProjectCounts.GetValueOrDefault(id),
                assigned.Count,
                assigned.Count(t => t.Status == "در حال انجام"),
                assigned.Count(t => t.Status is "در انتظار" or "بازبینی"),
                assigned.Count(t => IsOverdue(t.DueAt, t.Status, today)),
                assigned.Count(t => t.Status == "تکمیل‌شده"));
        })
        .OrderByDescending(x => x.Overdue)
        .ThenByDescending(x => x.Assigned)
        .ThenBy(x => x.Name)
        .Take(100)
        .ToList();

        return Page();
    }
}
