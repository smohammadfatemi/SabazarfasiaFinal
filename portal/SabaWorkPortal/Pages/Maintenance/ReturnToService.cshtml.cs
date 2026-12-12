using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class ReturnToServiceModel(PortalDbContext db) : PageModel
{
    public sealed record OrderOption(long Id, string Number, string AssetName);
    public sealed record ReleaseRow(long Id, string Number, string OrderNumber, string AssetName,
        string Requester, string? Approver, MaintenanceReturnToServiceStatus Status, DateTime CreatedAtUtc);
    public IReadOnlyList<OrderOption> EligibleOrders { get; private set; } = [];
    public IReadOnlyList<ReleaseRow> Releases { get; private set; } = [];
    public string? Notice { get; private set; }
    [BindProperty] public long WorkOrderId { get; set; }
    [BindProperty] public string InspectionResult { get; set; } = "";
    [BindProperty] public string SafetyVerification { get; set; } = "";
    [BindProperty] public string FunctionalTestResult { get; set; } = "";
    [BindProperty] public string? ProductionAcceptance { get; set; }
    [BindProperty] public string? RestrictionsOrConditions { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private async Task<bool> CanRequestAsync() { var r = await RoleAsync(); return User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager"; }
    private async Task<bool> CanApproveAsync() { var r = await RoleAsync(); return User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "QualityManager" or "ProductionManager"; }

    public async Task<IActionResult> OnGetAsync()
    {
        var r = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || r is "CompanyAdmin" or "ProductionManager" or "QualityManager" or "WarehouseManager")) return Forbid();
        Notice = TempData["MaintenanceReturnNotice"] as string;
        await LoadAsync(); return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanRequestAsync()) return Forbid();
        InspectionResult = (InspectionResult ?? "").Trim();
        SafetyVerification = (SafetyVerification ?? "").Trim();
        FunctionalTestResult = (FunctionalTestResult ?? "").Trim();
        if (CompanyId <= 0 || InspectionResult.Length is < 5 or > 2000 ||
            SafetyVerification.Length is < 5 or > 2000 || FunctionalTestResult.Length is < 5 or > 2000 ||
            (ProductionAcceptance?.Trim().Length ?? 0) > 2000 || (RestrictionsOrConditions?.Trim().Length ?? 0) > 2000)
            return await InvalidAsync("نتایج بازرسی، ایمنی و آزمون عملکرد باید کامل و معتبر باشند.");
        var order = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.Id == WorkOrderId);
        if (order is null || order.Status != MaintenanceWorkOrderStatus.Completed)
            return await InvalidAsync("درخواست بازگشت به سرویس فقط برای دستورکار تکمیل‌شده مجاز است.");
        if (await db.MaintenanceReturnToServices.AnyAsync(x => x.WorkOrderId == WorkOrderId &&
            (x.Status == MaintenanceReturnToServiceStatus.Submitted || x.Status == MaintenanceReturnToServiceStatus.Approved)))
            return await InvalidAsync("برای این دستورکار، پرونده بازگشت به سرویس فعال یا تأییدشده وجود دارد.");
        var number = $"RTS-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];
        db.MaintenanceReturnToServices.Add(new MaintenanceReturnToService {
            WorkOrderId = WorkOrderId, ReleaseNumber = number, InspectionResult = InspectionResult,
            SafetyVerification = SafetyVerification, FunctionalTestResult = FunctionalTestResult,
            ProductionAcceptance = Clean(ProductionAcceptance, 2000),
            RestrictionsOrConditions = Clean(RestrictionsOrConditions, 2000), RequestedByUserId = UserId
        });
        await db.SaveChangesAsync();
        TempData["MaintenanceReturnNotice"] = $"پرونده {number} به‌صورت پیش‌نویس ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitAsync(long id)
    {
        if (!await CanRequestAsync()) return Forbid();
        var item = await db.MaintenanceReturnToServices.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.RequestedByUserId != UserId || item.Status != MaintenanceReturnToServiceStatus.Draft)
            return await InvalidAsync("فقط درخواست‌دهنده می‌تواند پیش‌نویس خود را ارسال کند.");
        var order = await db.MaintenanceWorkOrders.SingleAsync(x => x.Id == item.WorkOrderId);
        var asset = await db.MaintenanceAssets.SingleAsync(x => x.Id == order.AssetId);
        if (asset.OperationalStatus != MaintenanceAssetOperationalStatus.UnderMaintenance && asset.OperationalStatus != MaintenanceAssetOperationalStatus.AwaitingRelease)
            return await InvalidAsync("Asset state does not permit a return-to-service submission.");
        asset.OperationalStatus = MaintenanceAssetOperationalStatus.AwaitingRelease;
        item.Status = MaintenanceReturnToServiceStatus.Submitted; item.SubmittedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceReturnNotice"] = "پرونده برای تأیید مستقل ارسال شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(long id)
    {
        if (!await CanApproveAsync()) return Forbid();
        var item = await db.MaintenanceReturnToServices.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Status != MaintenanceReturnToServiceStatus.Submitted || item.RequestedByUserId == UserId)
            return await InvalidAsync("تأیید باید توسط فردی مستقل از درخواست‌دهنده انجام شود.");
        var order = await db.MaintenanceWorkOrders.SingleAsync(x => x.Id == item.WorkOrderId);
        var asset = await db.MaintenanceAssets.SingleAsync(x => x.Id == order.AssetId);
        if (asset.OperationalStatus != MaintenanceAssetOperationalStatus.AwaitingRelease)
            return await InvalidAsync("Asset is not awaiting release; approval is blocked.");
        asset.OperationalStatus = MaintenanceAssetOperationalStatus.InService;
        item.Status = MaintenanceReturnToServiceStatus.Approved;
        item.ApprovedByUserId = UserId; item.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceReturnNotice"] = "بازگشت تجهیز به سرویس تأیید شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(long id)
    {
        if (!await CanApproveAsync()) return Forbid();
        var item = await db.MaintenanceReturnToServices.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Status != MaintenanceReturnToServiceStatus.Submitted || item.RequestedByUserId == UserId)
            return await InvalidAsync("رد پرونده باید توسط بازبین مستقل انجام شود.");
        var order = await db.MaintenanceWorkOrders.SingleAsync(x => x.Id == item.WorkOrderId);
        var asset = await db.MaintenanceAssets.SingleAsync(x => x.Id == order.AssetId);
        asset.OperationalStatus = MaintenanceAssetOperationalStatus.OutOfService;
        item.Status = MaintenanceReturnToServiceStatus.Rejected;
        item.ApprovedByUserId = UserId; item.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceReturnNotice"] = "پرونده رد شد؛ تجهیز تا ثبت و تأیید مجدد مجاز به بازگشت به سرویس نیست.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message) { ModelState.AddModelError("", message); await LoadAsync(); return Page(); }
    private async Task LoadAsync()
    {
        EligibleOrders = await (from o in db.MaintenanceWorkOrders.AsNoTracking()
            join a in db.MaintenanceAssets.AsNoTracking() on new { o.CompanyId, Id = o.AssetId } equals new { a.CompanyId, Id = a.Id }
            where o.Status == MaintenanceWorkOrderStatus.Completed &&
                !db.MaintenanceReturnToServices.Any(x => x.WorkOrderId == o.Id &&
                    (x.Status == MaintenanceReturnToServiceStatus.Submitted || x.Status == MaintenanceReturnToServiceStatus.Approved))
            orderby o.CompletedAtUtc descending
            select new OrderOption(o.Id, o.WorkOrderNumber, a.Name)).Take(300).ToListAsync();
        Releases = await (from x in db.MaintenanceReturnToServices.AsNoTracking()
            join o in db.MaintenanceWorkOrders.AsNoTracking() on new { x.CompanyId, Id = x.WorkOrderId } equals new { o.CompanyId, Id = o.Id }
            join a in db.MaintenanceAssets.AsNoTracking() on new { o.CompanyId, Id = o.AssetId } equals new { a.CompanyId, Id = a.Id }
            join u in db.Users.AsNoTracking() on x.RequestedByUserId equals u.Id
            join ap in db.Users.AsNoTracking() on x.ApprovedByUserId equals ap.Id into aps
            from ap in aps.DefaultIfEmpty()
            orderby x.CreatedAtUtc descending
            select new ReleaseRow(x.Id, x.ReleaseNumber, o.WorkOrderNumber, a.Name,
                u.DisplayName ?? u.UserName ?? u.Id, ap == null ? null : ap.DisplayName ?? ap.UserName,
                x.Status, x.CreatedAtUtc)).Take(300).ToListAsync();
    }
    private static string? Clean(string? v, int max) { var s = v?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length,max)]; }
}
