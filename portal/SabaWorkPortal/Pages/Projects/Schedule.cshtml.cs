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
        int DurationWorkingDays, string FinishJalali, int ProgressPercent, int FloatDays, int OffsetWorkingDays, int ResourceDelayWorkingDays, bool IsCritical);
    public sealed record CalendarExceptionRow(int Id, string DateJalali, string Name, bool IsWorkingDay);
    public sealed record ResourceRow(int Id, string Code, string Name, string ResourceType, int MaxUnitsPercent, decimal StandardRate);
    public sealed record AssignmentRow(int Id, int TaskId, string TaskTitle, int ResourceId, string ResourceName, int UnitsPercent, decimal WorkHours);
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
    public IReadOnlyList<CalendarExceptionRow> CalendarExceptions { get; private set; } = [];
    public IReadOnlyList<ResourceRow> Resources { get; private set; } = [];
    public IReadOnlyList<AssignmentRow> Assignments { get; private set; } = [];
    public IReadOnlyList<(int Id, string Name)> ResourceOptions { get; private set; } = [];

    [BindProperty] public int TaskId { get; set; }
    [BindProperty] public string PlannedStartJalali { get; set; } = "";
    [BindProperty] public int DurationWorkingDays { get; set; } = 1;
    [BindProperty] public int ProgressPercent { get; set; }
    [BindProperty] public int PredecessorTaskId { get; set; }
    [BindProperty] public int SuccessorTaskId { get; set; }
    [BindProperty] public string DependencyType { get; set; } = nameof(ProjectDependencyType.FinishToStart);
    [BindProperty] public int LagWorkingDays { get; set; }
    [BindProperty] public List<string> NonWorkingDayCodes { get; set; } = ["Friday"];
    [BindProperty] public int WorkMinutesPerDay { get; set; } = 480;
    [BindProperty] public string HolidayDateJalali { get; set; } = "";
    [BindProperty] public string HolidayName { get; set; } = "";
    [BindProperty] public bool HolidayIsWorkingDay { get; set; }
    [BindProperty] public string ResourceCode { get; set; } = "";
    [BindProperty] public string ResourceName { get; set; } = "";
    [BindProperty] public string ResourceType { get; set; } = "Work";
    [BindProperty] public int ResourceMaxUnitsPercent { get; set; } = 100;
    [BindProperty] public decimal ResourceStandardRate { get; set; }
    [BindProperty] public decimal ResourceOvertimeRate { get; set; }
    [BindProperty] public int AssignmentTaskId { get; set; }
    [BindProperty] public int AssignmentResourceId { get; set; }
    [BindProperty] public int AssignmentUnitsPercent { get; set; } = 100;
    [BindProperty] public decimal AssignmentWorkHours { get; set; }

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
            "resource" => "منابع و تخصیص‌ها ذخیره شدند.",
            "calendar" => "تقویم کاری پروژه ذخیره شد.",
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
        var savedCalendar = await db.ProjectWorkCalendars.AsNoTracking().FirstOrDefaultAsync(x => x.ProjectId == project.Id);
        var dayNames = (savedCalendar?.NonWorkingDaysCsv ?? "Friday").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var nonWorkingDays = dayNames.Select(x => Enum.TryParse<DayOfWeek>(x, true, out var day) ? (DayOfWeek?)day : null)
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        if (nonWorkingDays.Length == 0) nonWorkingDays = [DayOfWeek.Friday];
        NonWorkingDayCodes = nonWorkingDays.Select(x => x.ToString()).ToList();
        WorkMinutesPerDay = savedCalendar?.WorkMinutesPerDay ?? 480;
        var calendarExceptions = savedCalendar is null
            ? new List<ProjectCalendarException>()
            : await db.ProjectCalendarExceptions.AsNoTracking().Where(x => x.CalendarId == savedCalendar.Id).OrderBy(x => x.Date).ToListAsync();
        CalendarExceptions = calendarExceptions.Select(x => new CalendarExceptionRow(x.Id,
            PersianDateFormatter.Format(x.Date), x.Name, x.IsWorkingDay)).ToList();
        var holidayDates = calendarExceptions.Where(x => !x.IsWorkingDay).Select(x => DateOnly.FromDateTime(x.Date)).ToArray();
        var workingOverrides = calendarExceptions.Where(x => x.IsWorkingDay).Select(x => DateOnly.FromDateTime(x.Date)).ToArray();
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
        var resourceRows = await db.ProjectResources.AsNoTracking().Where(x => x.ProjectId == project.Id).OrderBy(x => x.Code).ToListAsync();
        Resources = resourceRows.Select(x => new ResourceRow(x.Id, x.Code, x.Name, x.ResourceType, x.MaxUnitsPercent, x.StandardRate)).ToList();
        ResourceOptions = resourceRows.Select(x => (x.Id, x.Name)).ToList();
        var assignmentRows = await db.ProjectTaskAssignments.AsNoTracking().Where(x => x.ProjectId == project.Id).ToListAsync();
        var resourceNames = resourceRows.ToDictionary(x => x.Id, x => x.Name);
        Assignments = assignmentRows.Select(x => new AssignmentRow(x.Id, x.TaskId,
            titles.GetValueOrDefault(x.TaskId, "ÙØ¹Ø§Ù„ÛŒØª Ø­Ø°Ùâ€ŒØ´Ø¯Ù‡"), x.ResourceId,
            resourceNames.GetValueOrDefault(x.ResourceId, "Ù…Ù†Ø¨Ø¹ Ø­Ø°Ùâ€ŒØ´Ø¯Ù‡"), x.UnitsPercent, x.WorkHours)).ToList();
        var resourceCapacities = resourceRows.ToDictionary(x => x.Id, x => x.MaxUnitsPercent);
        var resourceDemands = assignmentRows.Select(x => new ProjectTaskResourceDemand(x.TaskId, x.ResourceId, x.UnitsPercent)).ToArray();

        var activities = rows.Select(x => new ProjectScheduleActivity(
            x.Id, x.Title, DateOnly.FromDateTime((x.PlannedStartAt ?? project.DateStart).Date),
            Math.Max(1, x.DurationWorkingDays))).ToArray();
        try
        {
            var calendar = new ProjectWorkingCalendar(nonWorkingDays, holidayDates, workingOverrides);
            var dependencyInputs = links.Select(x => new ProjectScheduleDependency(x.PredecessorTaskId, x.SuccessorTaskId,
                Enum.Parse<ProjectDependencyType>(x.Type), x.LagWorkingDays)).ToArray();
            var result = new ProjectSchedulingEngine().Calculate(activities, dependencyInputs, calendar);
            IReadOnlyList<ScheduledActivity> scheduledActivities = result.Activities;
            var projectStart = result.ProjectStart;
            var projectFinish = result.ProjectFinish;
            var criticalPathIds = result.CriticalPathActivityIds;
            var resourceDelayByTask = new Dictionary<int, int>();
            if (resourceDemands.Length > 0)
            {
                var leveled = new ProjectResourceLevelingEngine().Level(activities, dependencyInputs,
                    resourceCapacities, resourceDemands, calendar);
                scheduledActivities = leveled.Activities.Select(x => x.Schedule).ToArray();
                resourceDelayByTask = leveled.Activities.ToDictionary(x => x.Schedule.Id, x => x.ResourceDelayWorkingDays);
                projectStart = leveled.ProjectStart;
                projectFinish = leveled.ProjectFinish;
                criticalPathIds = leveled.CriticalPathActivityIds;
            }
            ProjectStartJalali = PersianDateFormatter.Format(projectStart.ToDateTime(TimeOnly.MinValue));
            ProjectFinishJalali = PersianDateFormatter.Format(projectFinish.ToDateTime(TimeOnly.MinValue));
            ProjectDurationWorkingDays = Math.Max(1, calendar.WorkingDayDistance(projectStart, projectFinish) + 1);
            CriticalPathIds = criticalPathIds;
            var schedule = scheduledActivities.ToDictionary(x => x.Id);
            Tasks = rows.Select(x =>
            {
                var s = schedule[x.Id];
                return new TaskScheduleRow(x.Id, x.Title,
                    users.GetValueOrDefault(x.AssigneeId, "تخصیص‌نیافته"),
                    PersianDateFormatter.Format(s.EarlyStart.ToDateTime(TimeOnly.MinValue)),
                    x.DurationWorkingDays,
                    PersianDateFormatter.Format(s.EarlyFinish.ToDateTime(TimeOnly.MinValue)),
                    x.ProgressPercent, s.TotalFloatWorkingDays, calendar.WorkingDayDistance(projectStart, s.EarlyStart), resourceDelayByTask.GetValueOrDefault(x.Id), s.IsCritical);
            }).ToList();
        }
        catch (ArgumentException)
        {
            Error = "شبکه فعالیت‌ها دارای چرخه یا رابطه نامعتبر است؛ روابط را اصلاح کنید.";
            Tasks = rows.Select(x => new TaskScheduleRow(x.Id, x.Title,
                users.GetValueOrDefault(x.AssigneeId, "تخصیص‌نیافته"),
                PersianDateFormatter.Format((x.PlannedStartAt ?? project.DateStart).Date),
                x.DurationWorkingDays, "â€”", x.ProgressPercent, 0, 0, 0, false)).ToList();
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

    public async Task<IActionResult> OnPostSaveCalendarAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var parsedDays = NonWorkingDayCodes
            .Select(x => Enum.TryParse<DayOfWeek>(x, true, out var day) ? (DayOfWeek?)day : null)
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        if (parsedDays.Length == 0 || parsedDays.Length == 7 || parsedDays.Length != NonWorkingDayCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count()
            || WorkMinutesPerDay is < 1 or > 1440)
            return RedirectToPage(new { id, error = "invalid" });
        var calendar = await db.ProjectWorkCalendars.FirstOrDefaultAsync(x => x.ProjectId == id);
        if (calendar is null)
        {
            calendar = new ProjectWorkCalendar
            {
                CompanyId = db.CurrentCompanyId!.Value,
                ProjectId = id,
                Name = access.Project.Name + " calendar"
            };
            db.ProjectWorkCalendars.Add(calendar);
        }
        calendar.NonWorkingDaysCsv = string.Join(",", parsedDays);
        calendar.WorkMinutesPerDay = WorkMinutesPerDay;
        calendar.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "calendar" });
    }

    public async Task<IActionResult> OnPostAddCalendarExceptionAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        if (!PersianDateParser.TryParseDate(HolidayDateJalali, out var holidayDate)
            || string.IsNullOrWhiteSpace(HolidayName) || HolidayName.Trim().Length > 120)
            return RedirectToPage(new { id, error = "invalid" });
        var calendar = await db.ProjectWorkCalendars.FirstOrDefaultAsync(x => x.ProjectId == id);
        if (calendar is null)
        {
            calendar = new ProjectWorkCalendar
            {
                CompanyId = db.CurrentCompanyId!.Value,
                ProjectId = id,
                Name = access.Project.Name + " calendar",
                NonWorkingDaysCsv = "Friday"
            };
            db.ProjectWorkCalendars.Add(calendar);
            await db.SaveChangesAsync();
        }
        var date = holidayDate.ToDateTime(TimeOnly.MinValue);
        var existing = await db.ProjectCalendarExceptions.FirstOrDefaultAsync(x => x.CalendarId == calendar.Id && x.Date == date);
        if (existing is null)
        {
            db.ProjectCalendarExceptions.Add(new ProjectCalendarException
            {
                CompanyId = db.CurrentCompanyId!.Value,
                CalendarId = calendar.Id,
                Date = date,
                Name = HolidayName.Trim(),
                IsWorkingDay = HolidayIsWorkingDay
            });
        }
        else
        {
            existing.Name = HolidayName.Trim();
            existing.IsWorkingDay = HolidayIsWorkingDay;
        }
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "calendar" });
    }

    public async Task<IActionResult> OnPostDeleteCalendarExceptionAsync(int id, int exceptionId)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var calendar = await db.ProjectWorkCalendars.FirstOrDefaultAsync(x => x.ProjectId == id);
        if (calendar is null) return RedirectToPage(new { id, error = "notfound" });
        var exception = await db.ProjectCalendarExceptions.FirstOrDefaultAsync(x => x.Id == exceptionId && x.CalendarId == calendar.Id);
        if (exception is null) return RedirectToPage(new { id, error = "notfound" });
        db.ProjectCalendarExceptions.Remove(exception);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "calendar" });
    }
    public async Task<IActionResult> OnPostAddResourceAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var allowedTypes = new[] { "Work", "Material", "Cost" };
        if (string.IsNullOrWhiteSpace(ResourceCode) || ResourceCode.Trim().Length > 40 ||
            string.IsNullOrWhiteSpace(ResourceName) || ResourceName.Trim().Length > 160 ||
            !allowedTypes.Contains(ResourceType, StringComparer.Ordinal) ||
            ResourceMaxUnitsPercent is < 1 or > 10000 || ResourceStandardRate < 0 || ResourceOvertimeRate < 0)
            return RedirectToPage(new { id, error = "invalid" });
        if (await db.ProjectResources.AnyAsync(x => x.ProjectId == id && x.Code == ResourceCode.Trim()))
            return RedirectToPage(new { id, error = "invalid" });
        db.ProjectResources.Add(new ProjectResource
        {
            CompanyId = db.CurrentCompanyId!.Value,
            ProjectId = id,
            Code = ResourceCode.Trim(),
            Name = ResourceName.Trim(),
            ResourceType = ResourceType,
            MaxUnitsPercent = ResourceMaxUnitsPercent,
            StandardRate = ResourceStandardRate,
            OvertimeRate = ResourceOvertimeRate
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "resource" });
    }

    public async Task<IActionResult> OnPostAssignResourceAsync(int id)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        if (AssignmentUnitsPercent is < 1 or > 10000 || AssignmentWorkHours < 0)
            return RedirectToPage(new { id, error = "invalid" });
        var task = await db.ProjectTasks.FirstOrDefaultAsync(x => x.Id == AssignmentTaskId && x.ProjectId == id);
        var resource = await db.ProjectResources.FirstOrDefaultAsync(x => x.Id == AssignmentResourceId && x.ProjectId == id);
        if (task is null || resource is null) return RedirectToPage(new { id, error = "notfound" });
        if (AssignmentUnitsPercent > resource.MaxUnitsPercent)
            return RedirectToPage(new { id, error = "invalid" });
        var assignment = await db.ProjectTaskAssignments.FirstOrDefaultAsync(x =>
            x.ProjectId == id && x.TaskId == AssignmentTaskId && x.ResourceId == AssignmentResourceId);
        if (assignment is null)
        {
            assignment = new ProjectTaskAssignment
            {
                CompanyId = db.CurrentCompanyId!.Value,
                ProjectId = id,
                TaskId = AssignmentTaskId,
                ResourceId = AssignmentResourceId
            };
            db.ProjectTaskAssignments.Add(assignment);
        }
        assignment.UnitsPercent = AssignmentUnitsPercent;
        assignment.WorkHours = AssignmentWorkHours;
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "resource" });
    }

    public async Task<IActionResult> OnPostDeleteAssignmentAsync(int id, int assignmentId)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var assignment = await db.ProjectTaskAssignments.FirstOrDefaultAsync(x => x.Id == assignmentId && x.ProjectId == id);
        if (assignment is null) return RedirectToPage(new { id, error = "notfound" });
        db.ProjectTaskAssignments.Remove(assignment);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "resource" });
    }

    public async Task<IActionResult> OnPostDeleteResourceAsync(int id, int resourceId)
    {
        var access = await AccessAsync(id);
        if (access.Project is null) return NotFound();
        if (!access.Manage) return RedirectToPage(new { id, error = "forbidden" });
        var resource = await db.ProjectResources.FirstOrDefaultAsync(x => x.Id == resourceId && x.ProjectId == id);
        if (resource is null) return RedirectToPage(new { id, error = "notfound" });
        db.ProjectResources.Remove(resource);
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, notice = "resource" });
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
        var savedCalendar = await db.ProjectWorkCalendars.AsNoTracking().FirstOrDefaultAsync(x => x.ProjectId == id);
        var exceptions = savedCalendar is null
            ? new List<ProjectCalendarException>()
            : await db.ProjectCalendarExceptions.AsNoTracking().Where(x => x.CalendarId == savedCalendar.Id).ToListAsync();
        var nonWorkingDays = (savedCalendar?.NonWorkingDaysCsv ?? "Friday")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Enum.TryParse<DayOfWeek>(x, true, out var day) ? (DayOfWeek?)day : null)
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        if (nonWorkingDays.Length == 0) nonWorkingDays = [DayOfWeek.Friday];
        var calendar = new ProjectWorkingCalendar(
            nonWorkingDays,
            exceptions.Where(x => !x.IsWorkingDay).Select(x => DateOnly.FromDateTime(x.Date)),
            exceptions.Where(x => x.IsWorkingDay).Select(x => DateOnly.FromDateTime(x.Date)));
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
                calendar);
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
