using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class WorkOrdersModel(PortalDbContext db) : PageModel
{
    public sealed record AssetOption(int Id, string Code, string Name);
    public sealed record PlanOption(int Id, int AssetId, string Title);
    public sealed record ProductionOrderOption(long Id, string Number, string Product, decimal PlannedQuantity, ProductionOrderStatus Status);
    public sealed record UserOption(string Id, string Name);
    public sealed record WorkOrderRow(long Id, string Number, string AssetCode, string AssetName,
        string ResponsibleName, string? ProductionOrderNumber, MaintenanceStrategy Type, MaintenanceWorkOrderStatus Status,
        DateTime ScheduledUtc, DateTime OpenedUtc, DateTime? StartedUtc);

    public IReadOnlyList<AssetOption> Assets { get; private set; } = [];
    public IReadOnlyList<PlanOption> Plans { get; private set; } = [];
    public IReadOnlyList<ProductionOrderOption> ProductionOrders { get; private set; } = [];
    public IReadOnlyList<UserOption> Users { get; private set; } = [];
    public IReadOnlyList<WorkOrderRow> Orders { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public int AssetId { get; set; }
    [BindProperty] public int? PlanId { get; set; }
    [BindProperty] public long? ProductionOrderId { get; set; }
    [BindProperty] public MaintenanceStrategy WorkType { get; set; } = MaintenanceStrategy.Corrective;
    [BindProperty] public DateTime ScheduledDate { get; set; } = DateTime.Today;
    [BindProperty] public string ResponsibleUserId { get; set; } = "";
    [BindProperty] public string CompletionWorkPerformed { get; set; } = "";
    [BindProperty] public string? CompletionSafetyNotes { get; set; }
    [BindProperty] public string? CompletionFailureCause { get; set; }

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

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "QualityManager" or "Technician"))
            return Forbid();
        Notice = TempData["MaintenanceOrdersNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        ResponsibleUserId = (ResponsibleUserId ?? "").Trim();

        if (CompanyId <= 0 || !Enum.IsDefined(WorkType) || ScheduledDate == default ||
            ResponsibleUserId.Length is < 1 or > 450)
            return await InvalidAsync("اطلاعات دستورکار کامل یا معتبر نیست.");

        if (!await db.MaintenanceAssets.AnyAsync(x => x.Id == AssetId && x.IsActive))
            return await InvalidAsync("دارایی انتخاب‌شده فعال نیست یا به شرکت جاری تعلق ندارد.");

        if (ProductionOrderId.HasValue && !await db.ProductionOrders.AnyAsync(x => x.CompanyId == CompanyId && x.Id == ProductionOrderId.Value && (x.Status == ProductionOrderStatus.Planned || x.Status == ProductionOrderStatus.InProgress)))
            return await InvalidAsync("The linked production order must belong to this company and be planned or in progress.");

        if (WorkType == MaintenanceStrategy.Preventive && !PlanId.HasValue)
            return await InvalidAsync("A preventive work order must be linked to an active preventive plan.");

        if (PlanId.HasValue && !await db.MaintenancePlans.AnyAsync(x =>
                x.Id == PlanId.Value && x.AssetId == AssetId && x.IsActive))
            return await InvalidAsync("برنامه PM انتخاب‌شده متعلق به این دارایی فعال نیست.");

        if (!await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == CompanyId && x.UserId == ResponsibleUserId && x.IsActive))
            return await InvalidAsync("مسئول انتخاب‌شده عضو فعال شرکت جاری نیست.");

        if (PlanId.HasValue && await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.PlanId == PlanId.Value &&
            (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
            return await InvalidAsync("An open or in-progress work order already exists for this preventive plan.");

        var now = DateTime.UtcNow;
        var number = $"MWO-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];
        db.MaintenanceWorkOrders.Add(new MaintenanceWorkOrder
        {
            WorkOrderNumber = number,
            AssetId = AssetId,
            PlanId = PlanId,
            ProductionOrderId = ProductionOrderId,
            WorkType = WorkType,
            Status = MaintenanceWorkOrderStatus.Open,
            ScheduledAtUtc = DateTime.SpecifyKind(ScheduledDate.Date, DateTimeKind.Utc),
            OpenedAtUtc = now,
            ResponsibleUserId = ResponsibleUserId,
            CreatedByUserId = UserId
        });

        await db.SaveChangesAsync();
        TempData["MaintenanceOrdersNotice"] = $"دستورکار {number} ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLinkProductionOrderAsync(long id, long productionOrderId)
    {
        if (!await CanManageAsync()) return Forbid();
        var workOrder = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (workOrder is null) return NotFound();
        if (workOrder.ProductionOrderId.HasValue || workOrder.Status is not MaintenanceWorkOrderStatus.Open and not MaintenanceWorkOrderStatus.InProgress)
            return await InvalidAsync("Only an unlinked open or in-progress maintenance work order can be linked.");
        if (await db.MaintenanceWorkOrderLaborEntries.AnyAsync(x => x.CompanyId == CompanyId && x.WorkOrderId == id) ||
            await db.MaintenanceDowntimeEvents.AnyAsync(x => x.CompanyId == CompanyId && x.WorkOrderId == id))
            return await InvalidAsync("Link the production order before recording labor or downtime; existing records are not backfilled automatically.");
        var productionOrder = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == productionOrderId &&
            (x.Status == ProductionOrderStatus.Planned || x.Status == ProductionOrderStatus.InProgress));
        if (productionOrder is null) return await InvalidAsync("The selected production order is not active in this company.");

        workOrder.ProductionOrderId = productionOrder.Id;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "maintenance.workorder.production-linked",
            Description = $"Maintenance work order {workOrder.WorkOrderNumber} linked to production order {productionOrder.OrderNumber}.",
            EntityType = nameof(MaintenanceWorkOrder),
            EntityId = workOrder.WorkOrderNumber,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["MaintenanceOrdersNotice"] = "Production order linked. New maintenance labor and downtime costs will be posted to its cost ledger.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostStartAsync(long id)
    {
        var role = await RoleAsync();
        var isManager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager";
        var order = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (order is null) return NotFound();
        if (!isManager && (role != "Technician" || order.ResponsibleUserId != UserId)) return Forbid();
        if (order.Status != MaintenanceWorkOrderStatus.Open)
            return await InvalidAsync("فقط دستورکار باز قابل شروع است.");

        var asset = await db.MaintenanceAssets.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.AssetId && x.IsActive);
        if (asset is null) return NotFound();
        if (asset.OperationalStatus is not MaintenanceAssetOperationalStatus.InService and not MaintenanceAssetOperationalStatus.OutOfService)
            return await InvalidAsync("The asset is not currently released for service and cannot start another work order.");
        if (await db.MaintenanceWorkOrders.AnyAsync(x => x.CompanyId == CompanyId && x.AssetId == asset.Id && x.Id != order.Id &&
            (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress)))
            return await InvalidAsync("Another open or in-progress work order already exists for this asset.");
        asset.OperationalStatus = MaintenanceAssetOperationalStatus.UnderMaintenance;
        order.Status = MaintenanceWorkOrderStatus.InProgress;
        order.StartedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["MaintenanceOrdersNotice"] = "دستورکار وارد وضعیت در حال اجرا شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCompleteAsync(long id)
    {
        var order = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (order is null) return NotFound();
        var role = await RoleAsync();
        var isManager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager";
        if (!isManager && order.ResponsibleUserId != UserId) return Forbid();
        if (order.Status != MaintenanceWorkOrderStatus.InProgress)
            return await InvalidAsync("Only an in-progress work order can be completed.");
        CompletionWorkPerformed = (CompletionWorkPerformed ?? "").Trim();
        if (CompletionWorkPerformed.Length is < 5 or > 2000 ||
            (CompletionSafetyNotes?.Length ?? 0) > 2000 ||
            (CompletionFailureCause?.Length ?? 0) > 2000)
            return await InvalidAsync("Completion report is required and must be within the permitted length.");
        order.WorkPerformed = CompletionWorkPerformed;
        order.SafetyNotes = string.IsNullOrWhiteSpace(CompletionSafetyNotes) ? null : CompletionSafetyNotes.Trim();
        order.FailureCause = string.IsNullOrWhiteSpace(CompletionFailureCause) ? order.FailureCause : CompletionFailureCause.Trim();
        order.Status = MaintenanceWorkOrderStatus.Completed;
        order.CompletedAtUtc = DateTime.UtcNow;
        order.ClosedByUserId = UserId;
        if (order.PlanId.HasValue)
        {
            var plan = await db.MaintenancePlans.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.PlanId.Value);
            if (plan is not null)
            {
                plan.LastPerformedAtUtc = DateTime.UtcNow.Date;
                plan.NextDueAtUtc = DateTime.UtcNow.Date.AddDays(plan.IntervalDays);
            }
        }
        await db.SaveChangesAsync();
        TempData["MaintenanceOrdersNotice"] = "Work order completed; it is now eligible for the independent return-to-service review.";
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
        var technicianOnly = await RoleAsync() == "Technician";
        Assets = await db.MaintenanceAssets.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.AssetCode)
            .Select(x => new AssetOption(x.Id, x.AssetCode, x.Name)).ToListAsync();

        ProductionOrders = await (from order in db.ProductionOrders.AsNoTracking()
                                  join item in db.InventoryItems.AsNoTracking() on new { order.CompanyId, Id = order.ProductItemId } equals new { item.CompanyId, item.Id }
                                  where order.CompanyId == CompanyId && (order.Status == ProductionOrderStatus.Planned || order.Status == ProductionOrderStatus.InProgress)
                                  orderby order.PlannedStartUtc
                                  select new ProductionOrderOption(order.Id, order.OrderNumber, item.Name, order.PlannedQuantity, order.Status)).ToListAsync();

        Plans = await db.MaintenancePlans.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Title)
            .Select(x => new PlanOption(x.Id, x.AssetId, x.Title)).ToListAsync();

        Users = await (from membership in db.CompanyMemberships.AsNoTracking()
                       join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                       where membership.CompanyId == CompanyId && membership.IsActive
                       orderby user.DisplayName, user.UserName
                       select new UserOption(user.Id, user.DisplayName ?? user.UserName ?? user.Id))
            .ToListAsync();

        Orders = await (from order in db.MaintenanceWorkOrders.AsNoTracking()
                        join asset in db.MaintenanceAssets.AsNoTracking()
                            on new { order.CompanyId, Id = order.AssetId } equals new { asset.CompanyId, Id = asset.Id }
                        join production in db.ProductionOrders.AsNoTracking() on new { order.CompanyId, Id = order.ProductionOrderId } equals new { production.CompanyId, Id = (long?)production.Id } into productionGroup
                        from production in productionGroup.DefaultIfEmpty()
                        join membership in db.CompanyMemberships.AsNoTracking()
                            on new { order.CompanyId, UserId = order.ResponsibleUserId } equals new { membership.CompanyId, membership.UserId }
                        join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                        where membership.IsActive && (!technicianOnly || order.ResponsibleUserId == UserId)
                        orderby order.OpenedAtUtc descending
                        select new WorkOrderRow(order.Id, order.WorkOrderNumber, asset.AssetCode, asset.Name,
                            user.DisplayName ?? user.UserName ?? user.Id, production == null ? null : production.OrderNumber, order.WorkType, order.Status,
                            order.ScheduledAtUtc, order.OpenedAtUtc, order.StartedAtUtc))
            .Take(300).ToListAsync();
    }
}
