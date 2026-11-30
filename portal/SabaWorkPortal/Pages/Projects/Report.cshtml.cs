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
    public sealed record ProjectReportRow(string Name, string Owner, string Status, int Progress, int TaskCount, int CompletedCount, int OverdueCount, DateTime? DueAt);
    public sealed record MemberLoadRow(string Name, int Assigned, int Overdue, int Completed);

    public IReadOnlyList<ProjectReportRow> Projects { get; private set; } = [];
    public IReadOnlyList<MemberLoadRow> MemberLoads { get; private set; } = [];
    public int ProjectCount { get; private set; }
    public int ActiveProjectCount { get; private set; }
    public int TaskCount { get; private set; }
    public int OverdueTaskCount { get; private set; }
    public int CompletedTaskCount { get; private set; }
    public int OverallProgress { get; private set; }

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
            .Take(250)
            .ToListAsync();
        var projectIds = projects.Select(p => p.Id).ToList();
        var tasks = await db.ProjectTasks.AsNoTracking()
            .Where(t => projectIds.Contains(t.ProjectId))
            .ToListAsync();

        var userIds = projects.Select(p => p.OwnerId).Concat(tasks.Select(t => t.AssigneeId))
            .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

        var today = DateTime.Today;
        ProjectCount = projects.Count;
        ActiveProjectCount = projects.Count(p => p.Status != "تکمیل‌شده");
        TaskCount = tasks.Count;
        CompletedTaskCount = tasks.Count(t => t.Status == "تکمیل‌شده");
        OverdueTaskCount = tasks.Count(t => t.Status != "تکمیل‌شده" && t.DueAt.HasValue && t.DueAt.Value.Date < today);
        OverallProgress = TaskCount == 0 ? 0 : (int)Math.Round(CompletedTaskCount * 100.0 / TaskCount);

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
                projectTasks.Count(t => t.Status != "تکمیل‌شده" && t.DueAt.HasValue && t.DueAt.Value.Date < today),
                p.DateEnd);
        }).ToList();

        MemberLoads = tasks.GroupBy(t => t.AssigneeId)
            .Select(g => new MemberLoadRow(
                names.GetValueOrDefault(g.Key, "کاربر نامشخص"),
                g.Count(),
                g.Count(t => t.Status != "تکمیل‌شده" && t.DueAt.HasValue && t.DueAt.Value.Date < today),
                g.Count(t => t.Status == "تکمیل‌شده")))
            .OrderByDescending(x => x.Overdue).ThenByDescending(x => x.Assigned)
            .Take(30).ToList();

        return Page();
    }
}
