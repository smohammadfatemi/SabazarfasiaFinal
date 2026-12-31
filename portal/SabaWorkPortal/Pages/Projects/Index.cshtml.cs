using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    private static readonly string[] TaskStatuses = ["برای انجام", "در حال انجام", "در انتظار", "بازبینی", "تکمیل‌شده"];

    public sealed record TaskRow(int Id, string Title, string Description, string AssigneeId, string AssigneeName,
        DateTime? DueAt, string Status, TicketPriority Priority);
    public sealed record ProjectRow(int Id, string Name, string Summary, string OwnerId, string OwnerName,
        DateTime DateStart, DateTime? DateEnd, int ProgressPercent, string Status, IReadOnlyList<TaskRow> Tasks,
        IReadOnlyList<MemberRow> TeamMembers);
    public sealed record MemberRow(string Id, string Name);

    public IReadOnlyList<ProjectRow> Projects { get; private set; } = [];
    public IReadOnlyList<MemberRow> Members { get; private set; } = [];
    public bool CanManage { get; private set; }
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string ProjectName { get; set; } = "";
    [BindProperty] public string ProjectSummary { get; set; } = "";
    [BindProperty] public DateTime ProjectStart { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? ProjectEnd { get; set; }
    [BindProperty] public int EditProjectId { get; set; }
    [BindProperty] public string EditProjectName { get; set; } = "";
    [BindProperty] public string EditProjectSummary { get; set; } = "";
    [BindProperty] public string EditProjectOwnerId { get; set; } = "";
    [BindProperty] public DateTime EditProjectStart { get; set; }
    [BindProperty] public DateTime? EditProjectEnd { get; set; }
    [BindProperty] public List<string> ProjectMemberUserIds { get; set; } = [];
    [BindProperty] public int TeamProjectId { get; set; }
    [BindProperty] public int ProjectId { get; set; }
    [BindProperty] public string TaskTitle { get; set; } = "";
    [BindProperty] public string TaskDescription { get; set; } = "";
    [BindProperty] public string TaskAssigneeId { get; set; } = "";
    [BindProperty] public DateTime? TaskDueAt { get; set; }
    [BindProperty] public TicketPriority TaskPriority { get; set; } = TicketPriority.معمولی;
    [BindProperty] public int TaskId { get; set; }
    [BindProperty] public string TaskStatus { get; set; } = "برای انجام";

    private async Task<string?> ActiveRoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.UserId == userId && m.CompanyId == companyId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
    }

    private async Task<bool> IsActiveCompanyMemberAsync(string userId)
    {
        var companyId = db.CurrentCompanyId;
        return companyId is not null && await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(m => m.UserId == userId && m.CompanyId == companyId && m.IsActive);
    }

    private void RecordProjectActivity(string userId, string actionKey, string description, string entityType, string entityId)
    {
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = db.CurrentCompanyId!.Value,
            UserId = userId,
            ActionKey = actionKey,
            Description = description,
            EntityType = entityType,
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow
        });
    }

    private void NotifyProjectMember(string userId, string title, string message, string link = "/Projects")
    {
        if (string.IsNullOrWhiteSpace(userId)) return;
        db.Notifications.Add(new PortalNotification
        {
            CompanyId = db.CurrentCompanyId!.Value,
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task LoadPageAsync()
    {
        var role = await ActiveRoleAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;

        var memberships = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.IsActive)
            .Select(m => m.UserId).Distinct().ToListAsync();
        Members = await db.Users.AsNoTracking().Where(u => memberships.Contains(u.Id))
            .OrderBy(u => u.DisplayName)
            .Select(u => new MemberRow(u.Id, u.DisplayName)).ToListAsync();

        var projects = await db.Projects.AsNoTracking()
            .OrderByDescending(p => p.DateStart).Take(100).ToListAsync();
        var projectIds = projects.Select(p => p.Id).ToList();
        var tasks = await db.ProjectTasks.AsNoTracking().Where(t => projectIds.Contains(t.ProjectId))
            .OrderBy(t => t.DueAt).ThenByDescending(t => t.Priority).ToListAsync();
        var projectMembers = await db.ProjectMembers.AsNoTracking().Where(m => projectIds.Contains(m.ProjectId)).ToListAsync();
        var userIds = projects.Select(p => p.OwnerId).Concat(tasks.Select(t => t.AssigneeId)).Concat(projectMembers.Select(m => m.UserId))
            .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

        Projects = projects.Select(p => new ProjectRow(
            p.Id, p.Name, p.Summary, p.OwnerId,
            names.GetValueOrDefault(p.OwnerId, "کاربر نامشخص"),
            p.DateStart, p.DateEnd, p.ProgressPercent, p.Status,
            tasks.Where(t => t.ProjectId == p.Id).Select(t => new TaskRow(
                t.Id, t.Title, t.Description, t.AssigneeId,
                names.GetValueOrDefault(t.AssigneeId, "تخصیص‌نیافته"),
                t.DueAt, t.Status, t.Priority)).ToList(),
            projectMembers.Where(m => m.ProjectId == p.Id).Select(m => new MemberRow(m.UserId,
                names.GetValueOrDefault(m.UserId, "کاربر نامشخص"))).OrderBy(m => m.Name).ToList()
        )).ToList();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (await ActiveRoleAsync() is null && !User.IsInRole("SuperAdmin")) return Forbid();
        await LoadPageAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateProjectAsync()
    {
        var role = await ActiveRoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician")) return Forbid();
        if (string.IsNullOrWhiteSpace(ProjectName) || ProjectName.Trim().Length > 120
            || ProjectSummary?.Length > 1000 || (ProjectEnd.HasValue && ProjectEnd.Value.Date < ProjectStart.Date))
            return BadRequest("اطلاعات پروژه معتبر نیست.");
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null || !await IsActiveCompanyMemberAsync(userId)) return Forbid();

        var newProject = new WorkProject
        {
            CompanyId = companyId.Value,
            Name = ProjectName.Trim(),
            Summary = (ProjectSummary ?? "").Trim(),
            OwnerId = userId,
            DateStart = ProjectStart,
            DateEnd = ProjectEnd,
            ProgressPercent = 0,
            Status = "تعریف‌شده"
        };
        db.Projects.Add(newProject);
        await db.SaveChangesAsync();
        db.ProjectMembers.Add(new ProjectMember
        {
            CompanyId = companyId.Value,
            ProjectId = newProject.Id,
            UserId = userId,
            AddedByUserId = userId,
            AddedAt = DateTime.UtcNow
        });
        RecordProjectActivity(userId, "project.created", $"پروژه «{ProjectName.Trim()}» ایجاد شد و ایجادکننده به تیم پروژه افزوده شد.", "WorkProject", newProject.Id.ToString());
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditProjectAsync()
    {
        var role = await ActiveRoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role == "CompanyAdmin")) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || db.CurrentCompanyId is null || !await IsActiveCompanyMemberAsync(userId)) return Forbid();
        if (string.IsNullOrWhiteSpace(EditProjectName) || EditProjectName.Trim().Length > 120
            || EditProjectSummary?.Length > 1000 || string.IsNullOrWhiteSpace(EditProjectOwnerId)
            || (EditProjectEnd.HasValue && EditProjectEnd.Value.Date < EditProjectStart.Date))
            return BadRequest("اطلاعات ویرایش پروژه معتبر نیست.");
        if (!await IsActiveCompanyMemberAsync(EditProjectOwnerId))
            return BadRequest("مسئول انتخاب‌شده عضو فعال این شرکت نیست.");

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == EditProjectId);
        if (project is null) return NotFound();
        var oldName = project.Name;
        var oldOwnerId = project.OwnerId;
        var changes = new List<string>();
        if (oldName != EditProjectName.Trim()) changes.Add("عنوان پروژه تغییر کرد");
        if (project.Summary != (EditProjectSummary ?? "").Trim()) changes.Add("شرح پروژه به‌روزرسانی شد");
        if (oldOwnerId != EditProjectOwnerId) changes.Add("مسئول پروژه تغییر کرد");
        if (project.DateStart.Date != EditProjectStart.Date || project.DateEnd?.Date != EditProjectEnd?.Date) changes.Add("بازه زمانی پروژه تغییر کرد");

        project.Name = EditProjectName.Trim();
        project.Summary = (EditProjectSummary ?? "").Trim();
        project.OwnerId = EditProjectOwnerId;
        if (oldOwnerId != project.OwnerId
            && !await db.ProjectMembers.AnyAsync(m => m.ProjectId == project.Id && m.UserId == project.OwnerId))
        {
            db.ProjectMembers.Add(new ProjectMember
            {
                CompanyId = db.CurrentCompanyId!.Value,
                ProjectId = project.Id,
                UserId = project.OwnerId,
                AddedByUserId = userId,
                AddedAt = DateTime.UtcNow
            });
        }
        project.DateStart = EditProjectStart.Date;
        project.DateEnd = EditProjectEnd?.Date;
        if (changes.Count > 0)
        {
            RecordProjectActivity(userId, "project.updated", $"پروژه «{oldName}» ویرایش شد: {string.Join("، ", changes)}.", "WorkProject", project.Id.ToString());
            if (oldOwnerId != project.OwnerId)
            {
                NotifyProjectMember(oldOwnerId, "مسئولیت پروژه واگذار شد", $"مسئولیت پروژه «{project.Name}» به عضو دیگری واگذار شد.");
                NotifyProjectMember(project.OwnerId, "مسئولیت پروژه به شما واگذار شد", $"شما مسئول پروژه «{project.Name}» شده‌اید.");
            }
            await db.SaveChangesAsync();
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveProjectMembersAsync()
    {
        var role = await ActiveRoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician")) return Forbid();
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(actorId) || companyId is null || !await IsActiveCompanyMemberAsync(actorId)) return Forbid();

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == TeamProjectId);
        if (project is null) return NotFound();

        var requestedIds = (ProjectMemberUserIds ?? []).Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal).ToList();
        if (requestedIds.Count > 100) return BadRequest("حداکثر ۱۰۰ عضو برای هر پروژه قابل انتخاب است.");
        if (!requestedIds.Contains(project.OwnerId, StringComparer.Ordinal))
            requestedIds.Add(project.OwnerId);

        var activeIds = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.IsActive && requestedIds.Contains(m.UserId))
            .Select(m => m.UserId).Distinct().ToListAsync();
        if (activeIds.Count != requestedIds.Count)
            return BadRequest("یک یا چند عضو انتخاب‌شده، عضو فعال شرکت نیستند.");

        var current = await db.ProjectMembers.Where(m => m.ProjectId == project.Id).ToListAsync();
        var currentIds = current.Select(m => m.UserId).ToHashSet(StringComparer.Ordinal);
        var requestedSet = requestedIds.ToHashSet(StringComparer.Ordinal);
        var addedIds = requestedSet.Except(currentIds, StringComparer.Ordinal).ToList();
        var removed = current.Where(m => !requestedSet.Contains(m.UserId)).ToList();
        var removedIds = removed.Select(m => m.UserId).ToList();
        if (removedIds.Count > 0 && await db.ProjectTasks.AnyAsync(t =>
                t.ProjectId == project.Id && removedIds.Contains(t.AssigneeId) && t.Status != "تکمیل‌شده"))
            return BadRequest("ابتدا وظایف باز اعضای موردنظر را به اعضای دیگر واگذار کنید؛ سپس می‌توانید عضویت آن‌ها را حذف کنید.");

        foreach (var id in addedIds)
        {
            db.ProjectMembers.Add(new ProjectMember
            {
                CompanyId = companyId.Value,
                ProjectId = project.Id,
                UserId = id,
                AddedByUserId = actorId,
                AddedAt = DateTime.UtcNow
            });
            NotifyProjectMember(id, "به تیم پروژه افزوده شدید", $"شما به تیم پروژه «{project.Name}» اضافه شدید.");
        }
        foreach (var member in removed)
        {
            NotifyProjectMember(member.UserId, "عضویت شما در پروژه پایان یافت", $"عضویت شما در تیم پروژه «{project.Name}» حذف شد.");
            db.ProjectMembers.Remove(member);
        }

        if (addedIds.Count > 0 || removed.Count > 0)
        {
            RecordProjectActivity(actorId, "project.members.updated",
                $"اعضای تیم پروژه «{project.Name}» تغییر کرد؛ {addedIds.Count} عضو افزوده و {removed.Count} عضو حذف شد.",
                "WorkProject", project.Id.ToString());
            await db.SaveChangesAsync();
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddTaskAsync()
    {
        var role = await ActiveRoleAsync();
        var isManager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || db.CurrentCompanyId is null || !await IsActiveCompanyMemberAsync(userId)) return Forbid();
        if (string.IsNullOrWhiteSpace(TaskTitle) || TaskTitle.Trim().Length > 160 || TaskDescription?.Length > 1500
            || !Enum.IsDefined(TaskPriority)) return BadRequest("اطلاعات وظیفه معتبر نیست.");

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == ProjectId);
        if (project is null) return NotFound();
        if (!isManager && project.OwnerId != userId) return Forbid();

        var assignee = string.IsNullOrWhiteSpace(TaskAssigneeId) ? project.OwnerId : TaskAssigneeId;
        if (!await IsActiveCompanyMemberAsync(assignee)) return BadRequest("مسئول انتخاب‌شده عضو فعال این شرکت نیست.");
        if (!await db.ProjectMembers.AnyAsync(m => m.ProjectId == project.Id && m.UserId == assignee))
            return BadRequest("برای واگذاری وظیفه، فرد باید ابتدا عضو تیم همین پروژه باشد.");

        var createdTask = new ProjectTask
        {
            CompanyId = db.CurrentCompanyId.Value,
            ProjectId = project.Id,
            Title = TaskTitle.Trim(),
            Description = (TaskDescription ?? "").Trim(),
            AssigneeId = assignee,
            DueAt = TaskDueAt,
            PlannedStartAt = project.DateStart.Date,
            Status = "برای انجام",
            Priority = TaskPriority
        };
        db.ProjectTasks.Add(createdTask);
        await db.SaveChangesAsync();
        RecordProjectActivity(userId, "project.task.created", $"وظیفه «{TaskTitle.Trim()}» به پروژه «{project.Name}» افزوده شد.", "ProjectTask", createdTask.Id.ToString());
        if (assignee != userId)
            NotifyProjectMember(assignee, "وظیفه جدید به شما واگذار شد", $"وظیفه «{TaskTitle.Trim()}» در پروژه «{project.Name}» به شما واگذار شد.");
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateTaskAsync()
    {
        var role = await ActiveRoleAsync();
        var isManager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || db.CurrentCompanyId is null || !await IsActiveCompanyMemberAsync(userId)) return Forbid();
        if (!TaskStatuses.Contains(TaskStatus)) return BadRequest("وضعیت وظیفه معتبر نیست.");

        var task = await db.ProjectTasks.FirstOrDefaultAsync(t => t.Id == TaskId);
        if (task is null) return NotFound();
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == task.ProjectId);
        if (project is null) return NotFound();
        if (!isManager && task.AssigneeId != userId && project.OwnerId != userId) return Forbid();

        var previousStatus = task.Status;
        if (previousStatus == TaskStatus) return RedirectToPage();
        task.Status = TaskStatus;
        RecordProjectActivity(userId, "project.task.status_changed", $"وضعیت وظیفه «{task.Title}» از «{previousStatus}» به «{TaskStatus}» تغییر کرد.", "ProjectTask", task.Id.ToString());
        if (project.OwnerId != userId)
            NotifyProjectMember(project.OwnerId, "وضعیت وظیفه تغییر کرد", $"وضعیت وظیفه «{task.Title}» در پروژه «{project.Name}» به «{TaskStatus}» تغییر کرد.");
        var projectTasks = await db.ProjectTasks.Where(t => t.ProjectId == project.Id).ToListAsync();
        project.ProgressPercent = projectTasks.Count == 0 ? 0
            : (int)Math.Round(projectTasks.Count(t => t.Status == "تکمیل‌شده") * 100.0 / projectTasks.Count);
        if (projectTasks.All(t => t.Status == "تکمیل‌شده") && projectTasks.Count > 0) project.Status = "تکمیل‌شده";
        else if (projectTasks.Any(t => t.Status == "در حال انجام")) project.Status = "در حال انجام";
        else if (project.Status == "تکمیل‌شده") project.Status = "در حال انجام";
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}
