using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class PlansModel(PortalDbContext db) : PageModel
{
    public sealed record AssetOption(int Id, string Code, string Name);
    public sealed record UserOption(string Id, string Name);
    public sealed record PlanRow(int Id, int AssetId, string AssetCode, string AssetName, string Title,
        int IntervalDays, DateTime LastPerformedUtc, DateTime NextDueUtc, bool Active,
        string? RequiredSkill, string? RequiredTools, string? SafetyRequirements);

    public IReadOnlyList<AssetOption> Assets { get; private set; } = [];
    public IReadOnlyList<PlanRow> Plans { get; private set; } = [];
    public IReadOnlyList<UserOption> Users { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public int? PlanId { get; set; }
    [BindProperty] public int AssetId { get; set; }
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public int IntervalDays { get; set; } = 30;
    [BindProperty] public DateTime LastPerformedDate { get; set; } = DateTime.Today;
    [BindProperty] public string Checklist { get; set; } = "";
    [BindProperty] public string? RequiredSkill { get; set; }
    [BindProperty] public string? RequiredTools { get; set; }
    [BindProperty] public string? SafetyRequirements { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() =>
        CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();

    private async Task<bool> CanManageAsync()
    {
        var role = await RoleAsync();
        return User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager";
    }

    public async Task<IActionResult> OnGetAsync(int? editId)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))
            return Forbid();

        Notice = TempData["MaintenancePlansNotice"] as string;
        await LoadAsync();
        if (editId.HasValue)
        {
            var existing = await db.MaintenancePlans.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == editId.Value && x.IsActive);
            if (existing is null) return NotFound();
            PlanId = existing.Id; AssetId = existing.AssetId; Title = existing.Title; IntervalDays = existing.IntervalDays;
            LastPerformedDate = existing.LastPerformedAtUtc; Checklist = existing.Checklist; RequiredSkill = existing.RequiredSkill;
            RequiredTools = existing.RequiredTools; SafetyRequirements = existing.SafetyRequirements;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostGenerateWorkOrderAsync(int planId, string responsibleUserId, DateTime scheduledDate)
    {
        if (!await CanManageAsync()) return Forbid();
        responsibleUserId = (responsibleUserId ?? "").Trim();
        if (CompanyId <= 0 || planId <= 0 || scheduledDate == default || responsibleUserId.Length is < 1 or > 450)
            return await InvalidAsync("Invalid PM work order request.");

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var plan = await db.MaintenancePlans.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == planId && x.IsActive);
        if (plan is null) return await InvalidAsync("The selected preventive plan is not active in this company.");
        if (!await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.CompanyId == CompanyId && x.UserId == responsibleUserId && x.IsActive))
            return await InvalidAsync("The responsible employee is not an active member of this company.");
        if (await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.PlanId == plan.Id &&
            (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
            return await InvalidAsync("An open or in-progress work order already exists for this preventive plan.");

        var now = DateTime.UtcNow;
        var number = $"MWO-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];
        db.MaintenanceWorkOrders.Add(new MaintenanceWorkOrder
        {
            WorkOrderNumber = number,
            AssetId = plan.AssetId,
            PlanId = plan.Id,
            WorkType = MaintenanceStrategy.Preventive,
            Status = MaintenanceWorkOrderStatus.Open,
            ScheduledAtUtc = DateTime.SpecifyKind(scheduledDate.Date, DateTimeKind.Utc),
            OpenedAtUtc = now,
            ResponsibleUserId = responsibleUserId,
            CreatedByUserId = UserId
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "maintenance.pm.workorder-generated",
            Description = $"Preventive plan {plan.Title} generated work order {number}.",
            EntityType = nameof(MaintenancePlan),
            EntityId = plan.Id.ToString(),
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["MaintenancePlansNotice"] = $"Preventive maintenance work order {number} created.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        Title = (Title ?? "").Trim();
        Checklist = (Checklist ?? "").Trim();

        if (CompanyId <= 0 || Title.Length is < 3 or > 160 || IntervalDays is < 1 or > 3650 ||
            LastPerformedDate == default || Checklist.Length is < 5 or > 3000)
            return await InvalidAsync("Invalid preventive maintenance plan data.");

        if (!await db.MaintenanceAssets.AnyAsync(x => x.Id == AssetId && x.IsActive))
            return await InvalidAsync("Selected asset is not active in the current company.");

        DateTime last = DateTime.SpecifyKind(LastPerformedDate.Date, DateTimeKind.Utc);
        MaintenancePlan plan;
        if (PlanId.HasValue)
        {
            var existing = await db.MaintenancePlans.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PlanId.Value && x.IsActive);
            if (existing is null) return NotFound();
            plan = existing;
            var hasHistory = await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.PlanId == plan.Id);
            if (hasHistory && AssetId != plan.AssetId)
                return await InvalidAsync("The asset link cannot be changed after work-order history exists.");
            if (hasHistory) last = plan.LastPerformedAtUtc;
            if (await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.PlanId == plan.Id &&
                (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
                return await InvalidAsync("A plan with an open or in-progress work order cannot be edited.");
        }
        else
        {
            plan = new MaintenancePlan { CreatedByUserId = UserId };
            db.MaintenancePlans.Add(plan);
        }

        plan.AssetId = AssetId;
        plan.Title = Title;
        plan.IntervalDays = IntervalDays;
        plan.LastPerformedAtUtc = last;
        plan.NextDueAtUtc = last.AddDays(IntervalDays);
        plan.Checklist = Checklist;
        plan.RequiredSkill = Clean(RequiredSkill, 500);
        plan.RequiredTools = Clean(RequiredTools, 1000);
        plan.SafetyRequirements = Clean(SafetyRequirements, 2000);

        await db.SaveChangesAsync();
        TempData["MaintenancePlansNotice"] = PlanId.HasValue ? "Preventive maintenance plan updated." : "Preventive maintenance plan created.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var plan = await db.MaintenancePlans.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id && x.IsActive);
        if (plan is null) return NotFound();
        if (await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.PlanId == id &&
            (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
            return await InvalidAsync("A plan with an open or in-progress work order cannot be deactivated.");
        plan.IsActive = false;
        await db.SaveChangesAsync();
        TempData["MaintenancePlansNotice"] = "Preventive maintenance plan deactivated; its history has been retained.";
        return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        Assets = await db.MaintenanceAssets.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.AssetCode)
            .Select(x => new AssetOption(x.Id, x.AssetCode, x.Name)).ToListAsync();

        Users = await (from membership in db.CompanyMemberships.AsNoTracking()
                       join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                       where membership.CompanyId == CompanyId && membership.IsActive
                       orderby user.DisplayName, user.UserName
                       select new UserOption(user.Id, user.DisplayName ?? user.UserName ?? user.Id)).ToListAsync();

        Plans = await (from plan in db.MaintenancePlans.AsNoTracking()
                       join asset in db.MaintenanceAssets.AsNoTracking()
                           on new { plan.CompanyId, Id = plan.AssetId }
                           equals new { asset.CompanyId, Id = asset.Id }
                       orderby plan.NextDueAtUtc
                       select new PlanRow(plan.Id, plan.AssetId, asset.AssetCode, asset.Name, plan.Title,
                           plan.IntervalDays, plan.LastPerformedAtUtc, plan.NextDueAtUtc, plan.IsActive,
                           plan.RequiredSkill, plan.RequiredTools, plan.SafetyRequirements))
            .ToListAsync();
    }

    private static string? Clean(string? value, int max)
    {
        var cleaned = value?.Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned[..Math.Min(cleaned.Length, max)];
    }
}
