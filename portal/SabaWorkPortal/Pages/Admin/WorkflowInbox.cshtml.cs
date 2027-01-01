using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class WorkflowInboxModel(PortalDbContext db, WorkflowEngine engine) : PageModel
{
    public sealed record DefinitionOption(int Id, string WorkflowKey, string Name, int Version);
    public sealed record ActionOption(string ActionKey, string Label, string? RequiredRole);
    public sealed record TaskRow(int TaskId, int InstanceId, string Title, string WorkflowName,
        string StageName, int StageId, DateTime? DueAtUtc, string? AssignedToUserId,
        string? AssignedRole, IReadOnlyList<ActionOption> Actions);

    public IReadOnlyList<DefinitionOption> Definitions { get; private set; } = [];
    public IReadOnlyList<TaskRow> Tasks { get; private set; } = [];
    public int ActiveCount { get; private set; }
    public int OverdueCount { get; private set; }

    [BindProperty] public int DefinitionId { get; set; }
    [BindProperty] public string ReferenceType { get; set; } = "MANUAL";
    [BindProperty] public string ReferenceId { get; set; } = "";
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public int TaskId { get; set; }
    [BindProperty] public string ActionKey { get; set; } = "";
    [BindProperty] public string? DecisionNote { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (db.CurrentCompanyId is not > 0) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        await LoadAsync(userId, GetActorRoles());
        return Page();
    }

    public async Task<IActionResult> OnPostStartAsync()
    {
        if (db.CurrentCompanyId is not > 0) return Forbid();
        var companyId = db.CurrentCompanyId.Value;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        ReferenceType = (ReferenceType ?? "").Trim().ToUpperInvariant();
        ReferenceId = (ReferenceId ?? "").Trim();
        Title = (Title ?? "").Trim();
        if (!Regex.IsMatch(ReferenceType, "^[A-Z0-9][A-Z0-9._-]{1,79}$") ||
            ReferenceId.Length is < 1 or > 120 || Title.Length is < 2 or > 240)
        {
            TempData["Error"] = "اطلاعات مرجع فرایند معتبر نیست.";
            return RedirectToPage();
        }

        var definition = await db.WorkflowDefinitions.AsNoTracking().SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == DefinitionId && x.IsPublished && x.IsActive);
        if (definition is null) return NotFound();
        var latestVersionId = await db.WorkflowDefinitions.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.WorkflowKey == definition.WorkflowKey && x.IsPublished && x.IsActive)
            .OrderByDescending(x => x.Version).Select(x => x.Id).FirstAsync();
        if (latestVersionId != definition.Id)
        {
            TempData["Error"] = "برای شروع باید آخرین نسخه منتشرشده الگو را انتخاب کنید.";
            return RedirectToPage();
        }

        try
        {
            await engine.StartAsync(companyId, userId, definition.WorkflowKey,
                ReferenceType, ReferenceId, Title);
            TempData["Success"] = "فرایند آغاز شد و وظیفه مرحله نخست در کارتابل قرار گرفت.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "برای این رکورد فرایند فعال وجود دارد یا شروع هم‌زمان ثبت شده است.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDecideAsync()
    {
        if (db.CurrentCompanyId is not > 0) return Forbid();
        var companyId = db.CurrentCompanyId.Value;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        ActionKey = (ActionKey ?? "").Trim().ToUpperInvariant();
        DecisionNote = (DecisionNote ?? "").Trim();
        if (TaskId <= 0 || !Regex.IsMatch(ActionKey, "^[A-Z0-9][A-Z0-9._-]{0,79}$") ||
            DecisionNote?.Length > 2000)
        {
            TempData["Error"] = "اطلاعات تصمیم معتبر نیست.";
            return RedirectToPage();
        }

        try
        {
            await engine.CompleteTaskAsync(companyId, TaskId, userId,
                GetActorRoles(), ActionKey, DecisionNote);
            TempData["Success"] = "تصمیم ثبت شد و گردش‌کار به مرحله بعد منتقل شد.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "این وظیفه هم‌زمان تغییر کرده است؛ کارتابل را تازه‌سازی کنید.";
        }
        catch (UnauthorizedAccessException)
        {
            TempData["Error"] = "شما مسئول این وظیفه نیستید یا نقش لازم را ندارید.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage();
    }

    private string[] GetActorRoles() => User.Claims
        .Where(x => x.Type == ClaimTypes.Role || x.Type == "role" || x.Type == "roles")
        .Select(x => x.Value)
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private async Task LoadAsync(string userId, string[] roles)
    {
        var companyId = db.CurrentCompanyId!.Value;
        var now = DateTime.UtcNow;
        var published = await db.WorkflowDefinitions.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPublished && x.IsActive)
            .OrderBy(x => x.Name).ThenByDescending(x => x.Version).ToListAsync();
        Definitions = published.GroupBy(x => x.WorkflowKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderByDescending(x => x.Version).First())
            .OrderBy(x => x.Name)
            .Select(x => new DefinitionOption(x.Id, x.WorkflowKey, x.Name, x.Version)).ToList();

        ActiveCount = await db.WorkflowInstances.CountAsync(
            x => x.CompanyId == companyId && x.Status == "InProgress");
        OverdueCount = await db.WorkflowTasks.CountAsync(
            x => x.CompanyId == companyId && x.Status == "Pending" && x.DueAtUtc < now);

        var raw = await (from task in db.WorkflowTasks.AsNoTracking()
                         join instance in db.WorkflowInstances.AsNoTracking()
                           on new { task.CompanyId, task.InstanceId }
                           equals new { instance.CompanyId, InstanceId = instance.Id }
                         join stage in db.WorkflowStages.AsNoTracking()
                           on new { task.CompanyId, task.StageId }
                           equals new { stage.CompanyId, StageId = stage.Id }
                         join definition in db.WorkflowDefinitions.AsNoTracking()
                           on new { instance.CompanyId, instance.DefinitionId }
                           equals new { definition.CompanyId, DefinitionId = definition.Id }
                         where task.CompanyId == companyId && task.Status == "Pending" &&
                               instance.Status == "InProgress" &&
                               (task.AssignedToUserId == null || task.AssignedToUserId == userId) &&
                               (task.AssignedRole == null || roles.Contains(task.AssignedRole))
                         orderby task.DueAtUtc
                         select new
                         {
                             TaskId = task.Id,
                             InstanceId = instance.Id,
                             instance.Title,
                             WorkflowName = definition.Name,
                             StageName = stage.Name,
                             StageId = stage.Id,
                             task.DueAtUtc,
                             task.AssignedToUserId,
                             task.AssignedRole
                         }).Take(100).ToListAsync();

        var stageIds = raw.Select(x => x.StageId).Distinct().ToList();
        List<WorkflowTransition> transitions = stageIds.Count == 0
            ? []
            : await db.WorkflowTransitions.AsNoTracking()
                .Where(x => x.CompanyId == companyId && stageIds.Contains(x.FromStageId) &&
                    (x.RequiredRole == null || roles.Contains(x.RequiredRole)))
                .ToListAsync();

        Tasks = raw.Select(x => new TaskRow(
            x.TaskId, x.InstanceId, x.Title, x.WorkflowName, x.StageName, x.StageId,
            x.DueAtUtc, x.AssignedToUserId, x.AssignedRole,
            transitions.Where(t => t.FromStageId == x.StageId)
                .OrderBy(t => t.Label)
                .Select(t => new ActionOption(t.ActionKey, t.Label, t.RequiredRole)).ToList()
        )).ToList();
    }
}
