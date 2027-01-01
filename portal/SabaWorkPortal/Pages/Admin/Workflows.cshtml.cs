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
public sealed class WorkflowsModel(PortalDbContext db) : PageModel
{
    public sealed record QueueRow(int TaskId, int InstanceId, string Title, string WorkflowName,
        string StageName, string Status, DateTime? DueAtUtc, string? AssignedToUserId, string? AssignedRole);
    public IReadOnlyList<WorkflowDefinition> Definitions { get; private set; } = [];
    public IReadOnlyList<WorkflowStage> Stages { get; private set; } = [];
    public IReadOnlyList<WorkflowTransition> Transitions { get; private set; } = [];
    public IReadOnlyList<QueueRow> Queue { get; private set; } = [];
    public IReadOnlyList<WorkflowHistory> History { get; private set; } = [];
    public WorkflowDefinition? Selected { get; private set; }
    public int SelectedId { get; private set; }
    public int ActiveCount { get; private set; }
    public int OverdueCount { get; private set; }

    [BindProperty] public string WorkflowKey { get; set; } = "";
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public int DefinitionId { get; set; }
    [BindProperty] public string StageKey { get; set; } = "";
    [BindProperty] public string StageName { get; set; } = "";
    [BindProperty] public int Sequence { get; set; }
    [BindProperty] public string? RequiredRole { get; set; }
    [BindProperty] public string? AssignedUserId { get; set; }
    [BindProperty] public int? SlaHours { get; set; }
    [BindProperty] public bool IsStart { get; set; }
    [BindProperty] public bool IsTerminal { get; set; }
    [BindProperty] public int FromStageId { get; set; }
    [BindProperty] public int ToStageId { get; set; }
    [BindProperty] public string ActionKey { get; set; } = "";
    [BindProperty] public string Label { get; set; } = "";
    [BindProperty] public string? TransitionRequiredRole { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (!await CanManageAsync()) return Forbid();
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        WorkflowKey = (WorkflowKey ?? "").Trim().ToUpperInvariant();
        Name = (Name ?? "").Trim();
        Description = (Description ?? "").Trim();
        if (!Regex.IsMatch(WorkflowKey, "^[A-Z0-9][A-Z0-9._-]{1,79}$"))
            ModelState.AddModelError(nameof(WorkflowKey), "کلید گردش‌کار باید ۲ تا ۸۰ نویسه و شامل حروف لاتین، عدد، نقطه، خط تیره یا زیرخط باشد.");
        if (Name.Length is < 2 or > 200)
            ModelState.AddModelError(nameof(Name), "عنوان گردش‌کار باید بین ۲ تا ۲۰۰ نویسه باشد.");
        if (Description?.Length > 2000)
            ModelState.AddModelError(nameof(Description), "شرح بیش از حد مجاز است.");
        if (await db.WorkflowDefinitions.AnyAsync(x => x.CompanyId == companyId && x.WorkflowKey == WorkflowKey && x.Version == 1))
            ModelState.AddModelError(nameof(WorkflowKey), "این کلید قبلاً ثبت شده است.");
        if (!ModelState.IsValid)
        {
            await LoadAsync(null);
            return Page();
        }

        db.WorkflowDefinitions.Add(new WorkflowDefinition
        {
            CompanyId = companyId, WorkflowKey = WorkflowKey, Name = Name,
            Description = Description, Version = 1, IsActive = true,
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "تعریف گردش‌کار ایجاد شد؛ مراحل و گذارها را اضافه و سپس اعتبارسنجی و انتشار کنید.";
        return RedirectToPage(new { id = await db.WorkflowDefinitions.Where(x => x.CompanyId == companyId && x.WorkflowKey == WorkflowKey && x.Version == 1).Select(x => x.Id).SingleAsync() });
    }

    public async Task<IActionResult> OnPostAddStageAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var definition = await EditableDefinitionAsync(companyId, DefinitionId);
        if (definition is null) return NotFound();
        StageKey = (StageKey ?? "").Trim().ToUpperInvariant();
        StageName = (StageName ?? "").Trim();
        RequiredRole = string.IsNullOrWhiteSpace(RequiredRole) ? null : RequiredRole.Trim();
        AssignedUserId = string.IsNullOrWhiteSpace(AssignedUserId) ? null : AssignedUserId.Trim();
        if (!Regex.IsMatch(StageKey, "^[A-Z0-9][A-Z0-9._-]{0,79}$") || StageName.Length is < 2 or > 160 ||
            Sequence < 0 || (SlaHours.HasValue && SlaHours <= 0) || (IsStart && await db.WorkflowStages.AnyAsync(x => x.CompanyId == companyId && x.DefinitionId == definition.Id && x.IsStart)) ||
            await db.WorkflowStages.AnyAsync(x => x.CompanyId == companyId && x.DefinitionId == definition.Id && x.StageKey == StageKey))
        {
            TempData["Error"] = "اطلاعات مرحله نامعتبر یا تکراری است؛ کلید، عنوان، ترتیب، SLA و مرحله آغاز را بررسی کنید.";
            return RedirectToPage(new { id = definition.Id });
        }
        if (AssignedUserId is not null && !await db.CompanyMemberships.AnyAsync(x => x.CompanyId == companyId && x.UserId == AssignedUserId && x.IsActive))
        {
            TempData["Error"] = "کاربر تخصیص‌یافته عضو فعال این شرکت نیست.";
            return RedirectToPage(new { id = definition.Id });
        }
        db.WorkflowStages.Add(new WorkflowStage
        {
            CompanyId = companyId, DefinitionId = definition.Id, StageKey = StageKey,
            Name = StageName, Sequence = Sequence, RequiredRole = RequiredRole,
            AssignedUserId = AssignedUserId, SlaHours = SlaHours, IsStart = IsStart, IsTerminal = IsTerminal
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "مرحله ثبت شد.";
        return RedirectToPage(new { id = definition.Id });
    }

    public async Task<IActionResult> OnPostAddTransitionAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var definition = await EditableDefinitionAsync(companyId, DefinitionId);
        if (definition is null) return NotFound();
        ActionKey = (ActionKey ?? "").Trim().ToUpperInvariant();
        Label = (Label ?? "").Trim();
        var stages = await db.WorkflowStages.Where(x => x.CompanyId == companyId && x.DefinitionId == definition.Id)
            .Select(x => x.Id).ToListAsync();
        if (!stages.Contains(FromStageId) || !stages.Contains(ToStageId) || FromStageId == ToStageId ||
            !Regex.IsMatch(ActionKey, "^[A-Z0-9][A-Z0-9._-]{0,79}$") || Label.Length is < 2 or > 160 ||
            await db.WorkflowTransitions.AnyAsync(x => x.CompanyId == companyId && x.DefinitionId == definition.Id && x.FromStageId == FromStageId && x.ActionKey == ActionKey))
        {
            TempData["Error"] = "گذار نامعتبر یا تکراری است؛ مبدأ، مقصد و کلید اقدام را بررسی کنید.";
            return RedirectToPage(new { id = definition.Id });
        }
        db.WorkflowTransitions.Add(new WorkflowTransition
        {
            CompanyId = companyId, DefinitionId = definition.Id, FromStageId = FromStageId,
            ToStageId = ToStageId, ActionKey = ActionKey, Label = Label,
            RequiredRole = string.IsNullOrWhiteSpace(TransitionRequiredRole) ? null : TransitionRequiredRole.Trim()
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "گذار ثبت شد.";
        return RedirectToPage(new { id = definition.Id });
    }

    public async Task<IActionResult> OnPostPublishAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var definition = await EditableDefinitionAsync(companyId, id);
        if (definition is null) return NotFound();
        var stages = await db.WorkflowStages.Where(x => x.CompanyId == companyId && x.DefinitionId == id).ToListAsync();
        var transitions = await db.WorkflowTransitions.Where(x => x.CompanyId == companyId && x.DefinitionId == id).ToListAsync();
        var validation = WorkflowDefinitionValidator.Validate(stages, transitions);
        if (!validation.IsValid)
        {
            TempData["Error"] = "انتشار انجام نشد: " + string.Join(" | ", validation.Errors);
            return RedirectToPage(new { id });
        }
        definition.IsPublished = true;
        definition.IsActive = true;
        definition.PublishedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "نسخه معتبر گردش‌کار منتشر شد و برای شروع فرایندها آماده است.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCloneAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var source = await db.WorkflowDefinitions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id && x.IsPublished);
        if (source is null) return NotFound();
        var stages = await db.WorkflowStages.Where(x => x.CompanyId == companyId && x.DefinitionId == id).ToListAsync();
        var transitions = await db.WorkflowTransitions.Where(x => x.CompanyId == companyId && x.DefinitionId == id).ToListAsync();
        var clone = new WorkflowDefinition
        {
            CompanyId = companyId, WorkflowKey = source.WorkflowKey, Name = source.Name,
            Description = source.Description, Version = await db.WorkflowDefinitions.Where(x => x.CompanyId == companyId && x.WorkflowKey == source.WorkflowKey).MaxAsync(x => (int?)x.Version) + 1 ?? 1,
            IsActive = true, CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", CreatedAtUtc = DateTime.UtcNow
        };
        db.WorkflowDefinitions.Add(clone);
        await db.SaveChangesAsync();
        var map = new Dictionary<int, int>();
        foreach (var stage in stages)
        {
            var copy = new WorkflowStage
            {
                CompanyId = companyId, DefinitionId = clone.Id, StageKey = stage.StageKey, Name = stage.Name,
                Sequence = stage.Sequence, RequiredRole = stage.RequiredRole, AssignedUserId = stage.AssignedUserId,
                SlaHours = stage.SlaHours, IsStart = stage.IsStart, IsTerminal = stage.IsTerminal
            };
            db.WorkflowStages.Add(copy);
            await db.SaveChangesAsync();
            map[stage.Id] = copy.Id;
        }
        foreach (var transition in transitions)
            db.WorkflowTransitions.Add(new WorkflowTransition
            {
                CompanyId = companyId, DefinitionId = clone.Id, FromStageId = map[transition.FromStageId],
                ToStageId = map[transition.ToStageId], ActionKey = transition.ActionKey,
                Label = transition.Label, RequiredRole = transition.RequiredRole
            });
        await db.SaveChangesAsync();
        TempData["Success"] = "نسخه جدید برای ویرایش ساخته شد؛ نسخه منتشرشده قبلی بدون تغییر باقی ماند.";
        return RedirectToPage(new { id = clone.Id });
    }

    private async Task<WorkflowDefinition?> EditableDefinitionAsync(int companyId, int id) =>
        await db.WorkflowDefinitions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id && !x.IsPublished);

    private async Task<bool> CanManageAsync()
    {
        if (db.CurrentCompanyId is not > 0) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(userId) &&
            await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == db.CurrentCompanyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin");
    }

    private async Task LoadAsync(int? id)
    {
        var companyId = db.CurrentCompanyId!.Value;
        Definitions = await db.WorkflowDefinitions.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.WorkflowKey).ThenByDescending(x => x.Version).ToListAsync();
        ActiveCount = await db.WorkflowInstances.CountAsync(x => x.CompanyId == companyId && x.Status == "InProgress");
        OverdueCount = await db.WorkflowTasks.CountAsync(x => x.CompanyId == companyId && x.Status == "Pending" && x.DueAtUtc < DateTime.UtcNow);
        SelectedId = id ?? Definitions.FirstOrDefault(x => !x.IsPublished)?.Id ?? Definitions.FirstOrDefault()?.Id ?? 0;
        if (SelectedId == 0) return;
        Selected = Definitions.SingleOrDefault(x => x.Id == SelectedId);
        if (Selected is null) return;
        Stages = await db.WorkflowStages.AsNoTracking().Where(x => x.CompanyId == companyId && x.DefinitionId == SelectedId)
            .OrderBy(x => x.Sequence).ThenBy(x => x.Id).ToListAsync();
        Transitions = await db.WorkflowTransitions.AsNoTracking().Where(x => x.CompanyId == companyId && x.DefinitionId == SelectedId)
            .OrderBy(x => x.FromStageId).ThenBy(x => x.ActionKey).ToListAsync();
        Queue = await (from task in db.WorkflowTasks.AsNoTracking()
                       join instance in db.WorkflowInstances.AsNoTracking() on new { task.CompanyId, task.InstanceId } equals new { instance.CompanyId, InstanceId = instance.Id }
                       join stage in db.WorkflowStages.AsNoTracking() on new { task.CompanyId, task.StageId } equals new { stage.CompanyId, StageId = stage.Id }
                       join definition in db.WorkflowDefinitions.AsNoTracking() on new { instance.CompanyId, instance.DefinitionId } equals new { definition.CompanyId, DefinitionId = definition.Id }
                       where task.CompanyId == companyId && task.Status == "Pending" && instance.DefinitionId == SelectedId
                       orderby task.DueAtUtc
                       select new QueueRow(task.Id, instance.Id, instance.Title, definition.Name, stage.Name,
                           task.Status, task.DueAtUtc, task.AssignedToUserId, task.AssignedRole)).Take(30).ToListAsync();
        var instanceIds = await db.WorkflowInstances.AsNoTracking().Where(x => x.CompanyId == companyId && x.DefinitionId == SelectedId)
            .Select(x => x.Id).ToListAsync();
        History = await db.WorkflowHistories.AsNoTracking().Where(x => x.CompanyId == companyId && instanceIds.Contains(x.InstanceId))
            .OrderByDescending(x => x.OccurredAtUtc).Take(30).ToListAsync();
    }
}