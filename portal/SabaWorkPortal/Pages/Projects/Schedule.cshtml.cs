using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public sealed class ScheduleModel(PortalDbContext db) : PageModel
{
    public sealed record TaskScheduleRow(int Id, string Title, string Assignee, string StartJalali,
        int DurationWorkingDays, string FinishJalali, int ProgressPercent, int FloatDays, int OffsetWorkingDays, bool IsCritical);
    public sealed record DependencyRow(int Id, int PredecessorId, string PredecessorTitle,
        int SuccessorId, string SuccessorTitle, string Type, int LagWorkingDays);

    public int ProjectId { get; private set; }
    public string ProjectName { get; private set; } = "";
    public string ProjectStartJalali { get; private set; } = "";
    public string ProjectFinishJalali { get; private set; } = "";
    public int ProjectDurationWorkingDays { get; private set; }
    public bool CanManage { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyList<TaskScheduleRow> Tasks { get; private set; } = [];
    public IReadOnlyList<DependencyRow> Dependencies { get; private set; } = [];
    public IReadOnlyList<int> CriticalPathIds { get; private set; } = [];
    public IReadOnlyList<(int Id, string Title)> TaskOptions { get; private set; } = [];

    [BindProperty] public int TaskId { get; set; }
    [BindProperty] public string PlannedStartJalali { get; set; } = "";
    [BindProperty] public int DurationWorkingDays { get; set; } = 1;
    [BindProperty] public int ProgressPercent { get; set; }
    [BindProperty] public int PredecessorTaskId { get; set; }
    [BindProperty] public int SuccessorTaskId { get; set; }
    [BindProperty] public string DependencyType { get; set; } = nameof(ProjectDependencyType.FinishToStart);
    [BindProperty] public int LagWorkingDays { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private static readonly string[] DependencyTypes =
    [
        nameof(ProjectDependencyType.FinishToStart),
        nameof(ProjectDependencyType.StartToStart),
        nameof(ProjectDependencyType.FinishToFinish),
        nameof(ProjectDependencyType.StartToFinish)
    ];

    private async Task<(WorkProject? Project, bool Manage)> AccessAsync(int id)
    {
        if (db.CurrentCompanyId is null || string.IsNullOrWhiteSpace(UserId)) return (null, false);
        var project = await db.Projects.FirstOrDefaultAsync(x => x.Id == id);
        if (project is null) return (null, false);
        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.UserId == UserId && x.CompanyId == db.CurrentCompanyId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
        var manager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var member = await db.ProjectMembers.AnyAsync(x => x.ProjectId == id && x.UserId == UserId);
        if (!manager && project.OwnerId != UserId && !member) return (null, false);
        return (project, manager || project.OwnerId == UserId);
    }

    public async Task<IActionResult> OnGetAsync(int id, string? notice = null, string? error = null)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        await LoadAsync(access.Project, access.Manage);
        Notice = notice switch
        {
            "task" => "برنامه فعالیت ذخیره شد.",
            "dependency" => "رابطه پیش‌نیازی ثبت شد.",
            "deleted" => "رابطه پیش‌نیازی حذف شد.",
            _ => null
        };
        if (error is not null) Error = error switch
        {
            "invalid" => "اطلاعات واردشده معتبر نیست.",
            "cycle" => "این رابطه باعث ایجاد چرخه وابستگی می‌شود و ثبت نشد.",
            "notfound" => "فعالیت انتخاب‌شده در این پروژه پیدا نشد.",
            "forbidden" => "اجازه تغییر برنامه این پروژه را ندارید.",
            _ => null
        };
        return Page();
    }

    private async Task LoadAsync(WorkProject project, bool canManage)
    {
        ProjectId = project.Id;
        ProjectName = project.Name;
        CanManage = canManage;
        var rows = await db.ProjectTasks.AsNoTracking().Where(x => x.ProjectId == project.Id)
            .OrderBy(x => x.Id).ToListAsync();
        var userIds = rows.Select(x => x.AssigneeId).Where(x => x != "").Distinct().ToList();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName);
        var links = await db.ProjectTaskDependencies.AsNoTracking().Where(x => x.ProjectId == project.Id)
            .OrderBy(x => x.Id).ToListAsync();
        var titles = rows.ToDictionary(x => x.Id, x => x.Title);
        Dependencies = links.Select(x => new DependencyRow(x.Id, x.PredecessorTaskId,
            titles.GetValueOrDefault(x.PredecessorTaskId, "فعالیت حذف‌شده"), x.SuccessorTaskId,
            titles.GetValueOrDefault(x.SuccessorTaskId, "فعالیت حذف‌شده"), x.Type, x.LagWorkingDays)).ToList();
        TaskOptions = rows.Select(x => (x.Id, x.Title)).ToList();

        var activities = rows.Select(x => new ProjectScheduleActivity(
            x.Id, x.Title, DateOnly.FromDateTime((x.PlannedStartAt ?? project.DateStart).Date),
            Math.Max(1, x.DurationWorkingDays))).ToArray();
        try
        {
            var calendar = new ProjectWorkingCalendar([DayOfWeek.Friday]);
            var result = new ProjectSchedulingEngine().Calculate(
                activities,
                links.Select(x => new ProjectScheduleDependency(x.PredecessorTaskId, x.SuccessorTaskId,
                    Enum.Parse<ProjectDependencyType>(x.Type), x.LagWorkingDays)).ToArray(),
                calendar);
            ProjectStartJalali = PersianDateFormatter.Format(result.ProjectStart.ToDateTime(TimeOnly.MinValue));
            ProjectFinishJalali = PersianDateFormatter.Format(result.ProjectFinish.ToDateTime(TimeOnly.MinValue));
            ProjectDurationWorkingDays = Math.Max(1, calendar.WorkingDayDistance(result.ProjectStart, result.ProjectFinish) + 1);
            CriticalPathIds = result.CriticalPathActivityIds;
            var schedule = result.Activities.ToDictionary(x => x.Id);
            Tasks = rows.Select(x =>
            {
                var s = schedule[x.Id];
                return new TaskScheduleRow(x.Id, x.Title,
                    users.GetValueOrDefault(x.AssigneeId, "تخصیص‌نیافته"),
                    PersianDateFormatter.Format(s.EarlyStart.ToDateTime(TimeOnly.MinValue)),
                    x.DurationWorkingDays,
                    PersianDateFormatter.Format(s.EarlyFinish.ToDateTime(TimeOnly.MinValue)),
                    x.ProgressPercent, s.TotalFloatWorkingDays, calendar.WorkingDayDistance(result.ProjectStart, s.EarlyStart), s.IsCritical);
            }).ToList();
        }
        catch (ArgumentException)
        {
            Error = "شبکه فعالیت‌ها دارای چرخه یا رابطه نامعتبر است؛ روابط را اصلاح کنید.";
            Tasks = rows.Select(x => new TaskScheduleRow(x.Id, x.Title,
                users.GetValueOrDefault(x.AssigneeId, "تخصیص‌نیافته"),
                PersianDateFormatter.Format((x.PlannedStartAt ?? project.DateStart).Date),
                x.DurationWorkingDays, "â€”", x.ProgressPercent, 0, 0, false)).ToList();
        }
    }

    public async Task<IActionResult> OnPostSaveTaskAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        if (DurationWorkingDays is < 1 or > 100000 || ProgressPercent is < 0 or > 100 ||
            !PersianDateParser.TryParseDate(PlannedStartJalali, out var start))
            return RedirectToPage(new { id, error = "invalid" });
        var task = await db.ProjectTasks.FirstOrDefaultAsync(x => x.Id == TaskId && x.ProjectId == id);
        if (task is null) return RedirectToPage(new { id, error = "notfound" });
        task.PlannedStartAt = start.ToDateTime(TimeOnly.MinValue);
        task.DurationWorkingDays = DurationWorkingDays;
        task.ProgressPercent = ProgressPercent;
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "task" });
    }

    public async Task<IActionResult> OnPostAddDependencyAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        if (!DependencyTypes.Contains(DependencyType, StringComparer.Ordinal) ||
            PredecessorTaskId == SuccessorTaskId || LagWorkingDays is < -3650 or > 3650)
            return RedirectToPage(new { id, error = "invalid" });

        var rows = await db.ProjectTasks.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();
        if (!rows.Any(x => x.Id == PredecessorTaskId) || !rows.Any(x => x.Id == SuccessorTaskId))
            return RedirectToPage(new { id, error = "notfound" });
        if (await db.ProjectTaskDependencies.AnyAsync(x => x.ProjectId == id &&
            x.PredecessorTaskId == PredecessorTaskId && x.SuccessorTaskId == SuccessorTaskId))
            return RedirectToPage(new { id, error = "invalid" });

        var links = await db.ProjectTaskDependencies.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();
        var candidate = new ProjectScheduleDependency(PredecessorTaskId, SuccessorTaskId,
            Enum.Parse<ProjectDependencyType>(DependencyType), LagWorkingDays);
        try
        {
            _ = new ProjectSchedulingEngine().Calculate(
                rows.Select(x => new ProjectScheduleActivity(x.Id, x.Title,
                    DateOnly.FromDateTime((x.PlannedStartAt ?? access.Project.DateStart).Date),
                    Math.Max(1, x.DurationWorkingDays))).ToArray(),
                links.Select(x => new ProjectScheduleDependency(x.PredecessorTaskId, x.SuccessorTaskId,
                    Enum.Parse<ProjectDependencyType>(x.Type), x.LagWorkingDays)).Append(candidate).ToArray(),
                new ProjectWorkingCalendar([DayOfWeek.Friday]));
        }
        catch (ArgumentException)
        {
            return RedirectToPage(new { id, error = "cycle" });
        }

        db.ProjectTaskDependencies.Add(new ProjectTaskDependency
        {
            CompanyId = db.CurrentCompanyId!.Value,
            ProjectId = id,
            PredecessorTaskId = PredecessorTaskId,
            SuccessorTaskId = SuccessorTaskId,
            Type = DependencyType,
            LagWorkingDays = LagWorkingDays,
            CreatedByUserId = UserId
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "dependency" });
    }

    public async Task<IActionResult> OnPostDeleteDependencyAsync(int id, int dependencyId)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var link = await db.ProjectTaskDependencies.FirstOrDefaultAsync(x => x.Id == dependencyId && x.ProjectId == id);
        if (link is null) return RedirectToPage(new { id, error = "notfound" });
        db.ProjectTaskDependencies.Remove(link);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "deleted" });
    }
}
