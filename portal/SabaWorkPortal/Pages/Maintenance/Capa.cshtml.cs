using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class CapaModel(PortalDbContext db) : PageModel
{
    public sealed record RcaOption(long Id, long WorkOrderId, string Number, string OrderNumber);
    public sealed record UserOption(string Id, string Name);
    public sealed record CapaRow(long Id, string Number, string OrderNumber, string Type, string Description,
        string Owner, DateTime DueUtc, MaintenanceCapaStatus Status);
    public IReadOnlyList<RcaOption> Rcas { get; private set; } = [];
    public IReadOnlyList<UserOption> Users { get; private set; } = [];
    public IReadOnlyList<CapaRow> Actions { get; private set; } = [];
    public string? Notice { get; private set; }
    [BindProperty] public long RcaId { get; set; }
    [BindProperty] public string ActionType { get; set; } = "Corrective";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string OwnerUserId { get; set; } = "";
    [BindProperty] public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
    [BindProperty] public string? EffectivenessCriteria { get; set; }
    [BindProperty] public long ActionId { get; set; }
    [BindProperty] public string CompletionEvidence { get; set; } = "";
    [BindProperty] public string EffectivenessEvidence { get; set; } = "";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private async Task<bool> CanManageAsync() { var r = await RoleAsync(); return User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager"; }

    public async Task<IActionResult> OnGetAsync()
    {
        var r = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager" or "WarehouseManager")) return Forbid();
        Notice = TempData["MaintenanceCapaNotice"] as string; await LoadAsync(); return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        ActionType = (ActionType ?? "").Trim(); Description = (Description ?? "").Trim(); OwnerUserId = (OwnerUserId ?? "").Trim();
        if (CompanyId <= 0 || ActionType is not ("Corrective" or "Preventive") || Description.Length is < 10 or > 2000 ||
            OwnerUserId.Length is < 1 or > 450 || DueDate == default || (EffectivenessCriteria?.Trim().Length ?? 0) > 2000)
            return await InvalidAsync("اطلاعات اقدام اصلاحی/پیشگیرانه معتبر نیست.");
        var rca = await db.MaintenanceRootCauseAnalyses.SingleOrDefaultAsync(x => x.Id == RcaId && x.Status == MaintenanceRcaStatus.Approved);
        if (rca is null) return await InvalidAsync("اقدام فقط به تحلیل علت ریشه‌ای تأییدشده متصل می‌شود.");
        if (!await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.CompanyId == CompanyId && x.UserId == OwnerUserId && x.IsActive))
            return await InvalidAsync("مسئول اقدام عضو فعال شرکت جاری نیست.");
        var number = $"CAPA-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..32];
        db.MaintenanceCapaActions.Add(new MaintenanceCapaAction {
            WorkOrderId = rca.WorkOrderId, RcaId = rca.Id, ActionNumber = number, ActionType = ActionType,
            ActionDescription = Description, OwnerUserId = OwnerUserId, DueAtUtc = DateTime.SpecifyKind(DueDate.Date, DateTimeKind.Utc),
            EffectivenessCriteria = Clean(EffectivenessCriteria, 2000), CreatedByUserId = UserId
        });
        await db.SaveChangesAsync();
        TempData["MaintenanceCapaNotice"] = $"اقدام {number} ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCompleteAsync()
    {
        var action = await db.MaintenanceCapaActions.SingleOrDefaultAsync(x => x.Id == ActionId);
        if (action is null) return NotFound();
        if (action.OwnerUserId != UserId && !await CanManageAsync()) return Forbid();
        CompletionEvidence = (CompletionEvidence ?? "").Trim();
        if (action.Status is not (MaintenanceCapaStatus.Open or MaintenanceCapaStatus.InProgress) || CompletionEvidence.Length is < 5 or > 2000)
            return await InvalidAsync("برای تکمیل اقدام، شواهد اجرا لازم است.");
        action.CompletionEvidence = CompletionEvidence; action.CompletedAtUtc = DateTime.UtcNow;
        action.Status = MaintenanceCapaStatus.PendingEffectiveness;
        await db.SaveChangesAsync();
        TempData["MaintenanceCapaNotice"] = "اقدام تکمیل شد و برای ارزیابی اثربخشی در انتظار بررسی قرار گرفت.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReviewEffectivenessAsync()
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "QualityManager")) return Forbid();
        var action = await db.MaintenanceCapaActions.SingleOrDefaultAsync(x => x.Id == ActionId);
        if (action is null) return NotFound();
        EffectivenessEvidence = (EffectivenessEvidence ?? "").Trim();
        if (action.Status != MaintenanceCapaStatus.PendingEffectiveness || action.CreatedByUserId == UserId ||
            action.OwnerUserId == UserId || EffectivenessEvidence.Length is < 5 or > 2000)
            return await InvalidAsync("بازبینی اثربخشی باید مستقل از ایجادکننده و مجری و همراه با شواهد باشد.");
        action.EffectivenessEvidence = EffectivenessEvidence;
        action.EffectivenessReviewedByUserId = UserId;
        action.EffectivenessReviewedAtUtc = DateTime.UtcNow;
        action.Status = MaintenanceCapaStatus.Effective;
        await db.SaveChangesAsync();
        TempData["MaintenanceCapaNotice"] = "اثربخشی اقدام تأیید شد.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message) { ModelState.AddModelError("", message); await LoadAsync(); return Page(); }
    private async Task LoadAsync()
    {
        Rcas = await (from r in db.MaintenanceRootCauseAnalyses.AsNoTracking()
            join o in db.MaintenanceWorkOrders.AsNoTracking() on new { r.CompanyId, Id = r.WorkOrderId } equals new { o.CompanyId, Id = o.Id }
            where r.Status == MaintenanceRcaStatus.Approved
            orderby r.CreatedAtUtc descending select new RcaOption(r.Id, r.WorkOrderId, r.AnalysisNumber, o.WorkOrderNumber)).Take(300).ToListAsync();
        Users = await (from m in db.CompanyMemberships.AsNoTracking()
            join u in db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.CompanyId == CompanyId && m.IsActive
            orderby u.DisplayName, u.UserName
            select new UserOption(u.Id, u.DisplayName ?? u.UserName ?? u.Id)).ToListAsync();
        Actions = await (from x in db.MaintenanceCapaActions.AsNoTracking()
            join o in db.MaintenanceWorkOrders.AsNoTracking() on new { x.CompanyId, Id = x.WorkOrderId } equals new { o.CompanyId, Id = o.Id }
            join u in db.Users.AsNoTracking() on x.OwnerUserId equals u.Id
            orderby x.DueAtUtc
            select new CapaRow(x.Id, x.ActionNumber, o.WorkOrderNumber, x.ActionType, x.ActionDescription,
                u.DisplayName ?? u.UserName ?? u.Id, x.DueAtUtc, x.Status)).Take(300).ToListAsync();
    }
    private static string? Clean(string? v, int max) { var s = v?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length,max)]; }
}
