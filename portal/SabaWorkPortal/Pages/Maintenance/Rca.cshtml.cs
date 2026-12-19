using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class RcaModel(PortalDbContext db) : PageModel
{
    public sealed record OrderOption(long Id, string Number, string AssetName);
    public sealed record RcaRow(long Id, string Number, string OrderNumber, string Methodology,
        string RootCause, MaintenanceRcaStatus Status, string Analyst, string? Reviewer, DateTime CreatedAtUtc);
    public IReadOnlyList<OrderOption> Orders { get; private set; } = [];
    public IReadOnlyList<RcaRow> Analyses { get; private set; } = [];
    public string? Notice { get; private set; }
    [BindProperty] public long WorkOrderId { get; set; }
    [BindProperty] public string Methodology { get; set; } = "5 Why";
    [BindProperty] public string ProblemStatement { get; set; } = "";
    [BindProperty] public string EvidenceSummary { get; set; } = "";
    [BindProperty] public string RootCause { get; set; } = "";
    [BindProperty] public string? ContributingFactors { get; set; }
    [BindProperty] public string? ContainmentAction { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private async Task<bool> CanManageAsync() { var r = await RoleAsync(); return User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager"; }

    public async Task<IActionResult> OnGetAsync()
    {
        var r = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager" or "WarehouseManager")) return Forbid();
        Notice = TempData["MaintenanceRcaNotice"] as string;
        await LoadAsync(); return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        Methodology = (Methodology ?? "").Trim(); ProblemStatement = (ProblemStatement ?? "").Trim();
        EvidenceSummary = (EvidenceSummary ?? "").Trim(); RootCause = (RootCause ?? "").Trim();
        if (CompanyId <= 0 || Methodology.Length is < 2 or > 160 || ProblemStatement.Length is < 10 or > 2000 ||
            EvidenceSummary.Length is < 10 or > 3000 || RootCause.Length is < 10 or > 3000)
            return await InvalidAsync("اطلاعات تحلیل علت ریشه‌ای کامل یا معتبر نیست.");
        var order = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.Id == WorkOrderId);
        if (order is null || order.Status == MaintenanceWorkOrderStatus.Cancelled)
            return await InvalidAsync("دستورکار معتبر و قابل تحلیل انتخاب نشده است.");
        var number = $"RCA-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];
        db.MaintenanceRootCauseAnalyses.Add(new MaintenanceRootCauseAnalysis {
            WorkOrderId = WorkOrderId, AnalysisNumber = number, Methodology = Methodology,
            ProblemStatement = ProblemStatement, EvidenceSummary = EvidenceSummary, RootCause = RootCause,
            ContributingFactors = Clean(ContributingFactors, 2000), ContainmentAction = Clean(ContainmentAction, 2000),
            AnalystUserId = UserId
        });
        await db.SaveChangesAsync();
        TempData["MaintenanceRcaNotice"] = $"تحلیل {number} در وضعیت پیش‌نویس ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitAsync(long id)
    {
        if (!await CanManageAsync()) return Forbid();
        var rca = await db.MaintenanceRootCauseAnalyses.SingleOrDefaultAsync(x => x.Id == id);
        if (rca is null) return NotFound();
        if (rca.Status != MaintenanceRcaStatus.Draft || rca.AnalystUserId != UserId)
            return await InvalidAsync("فقط تحلیل پیش‌نویس توسط تحلیلگر آن قابل ارسال است.");
        rca.Status = MaintenanceRcaStatus.Submitted; rca.SubmittedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceRcaNotice"] = "تحلیل برای بازبینی ارسال شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(long id)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "QualityManager")) return Forbid();
        var rca = await db.MaintenanceRootCauseAnalyses.SingleOrDefaultAsync(x => x.Id == id);
        if (rca is null) return NotFound();
        if (rca.Status != MaintenanceRcaStatus.Submitted || rca.AnalystUserId == UserId)
            return await InvalidAsync("تأیید نیازمند تحلیل ارسال‌شده و بازبین مستقل است.");
        rca.Status = MaintenanceRcaStatus.Approved; rca.ReviewedByUserId = UserId; rca.ReviewedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceRcaNotice"] = "تحلیل علت ریشه‌ای تأیید شد.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message) { ModelState.AddModelError("", message); await LoadAsync(); return Page(); }
    private async Task LoadAsync()
    {
        Orders = await (from o in db.MaintenanceWorkOrders.AsNoTracking()
            join a in db.MaintenanceAssets.AsNoTracking() on new { o.CompanyId, Id = o.AssetId } equals new { a.CompanyId, Id = a.Id }
            where o.Status != MaintenanceWorkOrderStatus.Cancelled
            orderby o.OpenedAtUtc descending select new OrderOption(o.Id, o.WorkOrderNumber, a.Name)).Take(300).ToListAsync();
        Analyses = await (from x in db.MaintenanceRootCauseAnalyses.AsNoTracking()
            join o in db.MaintenanceWorkOrders.AsNoTracking() on new { x.CompanyId, Id = x.WorkOrderId } equals new { o.CompanyId, Id = o.Id }
            join u in db.Users.AsNoTracking() on x.AnalystUserId equals u.Id
            join reviewer in db.Users.AsNoTracking() on x.ReviewedByUserId equals reviewer.Id into reviewers
            from reviewer in reviewers.DefaultIfEmpty()
            orderby x.CreatedAtUtc descending
            select new RcaRow(x.Id, x.AnalysisNumber, o.WorkOrderNumber, x.Methodology, x.RootCause, x.Status,
                u.DisplayName ?? u.UserName ?? u.Id, reviewer == null ? null : reviewer.DisplayName ?? reviewer.UserName, x.CreatedAtUtc))
            .Take(300).ToListAsync();
    }
    private static string? Clean(string? v, int max) { var s = v?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length,max)]; }
}
