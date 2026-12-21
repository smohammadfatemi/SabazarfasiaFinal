using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Manufacturing;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record BomRow(int Id, string ProductSku, string ProductName, string Version, decimal OutputQuantity, ManufacturingBomStatus Status, int ComponentCount);
    public sealed record OrderRow(long Id, string Number, string ProductName, decimal Planned, decimal Good, decimal Scrap, ProductionOrderStatus Status, string TotalCostDisplay);
    public sealed record IssueRow(long Id, string OrderNumber, string ItemName, string LotCode, decimal Quantity, decimal ExtendedCost, InventoryValuationMethod ValuationMethod, DateTime IssuedAtUtc);
    public sealed record OperationRow(long Id, string OrderNumber, string Name, decimal Input, decimal Good, decimal Scrap, decimal Rework, decimal LaborMinutes, decimal MachineMinutes, decimal DowntimeMinutes, decimal EnergyKwh);
    public sealed record ActionRow(long Id, string Title, string Owner, DateTime DueAtUtc, CorrectiveActionStatus Status, decimal? Score);
    public sealed record KpiRow(string Name, string Value, string Unit, string Description);
    public sealed record CostRateRow(ManufacturingCostRateType Type, decimal Rate, string Currency, DateTime EffectiveFromUtc);
    public sealed record CostEntryRow(string OrderNumber, ProductionCostCategory Category, decimal Amount, string Currency, string Description, decimal? Quantity, decimal? UnitRate, DateTime OccurredAtUtc);
    public sealed record TraceabilityRow(string Relation, string OrderNumber, string RelatedLotCode, string ItemName, decimal Quantity, DateTime AtUtc);

    public IReadOnlySet<string> AllowedStages { get; private set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public string CurrentStage { get; private set; } = "dashboard";
    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<InventoryLot> AvailableLots { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<BomRow> Boms { get; private set; } = [];
    public IReadOnlyList<OrderRow> Orders { get; private set; } = [];
    public IReadOnlyList<IssueRow> Issues { get; private set; } = [];
    public IReadOnlyList<OperationRow> Operations { get; private set; } = [];
    public IReadOnlyList<ActionRow> Actions { get; private set; } = [];
    public IReadOnlyList<KpiRow> Kpis { get; private set; } = [];
    public IReadOnlyList<CostRateRow> CostRates { get; private set; } = [];
    public IReadOnlyList<CostEntryRow> CostEntries { get; private set; } = [];
    public IReadOnlyList<TraceabilityRow> TraceabilityRows { get; private set; } = [];
    public string TraceabilityLotCode { get; private set; } = "";
    public string? TraceabilityItemName { get; private set; }
    public string? TraceabilityLotStatus { get; private set; }
    public string? TraceabilityMessage { get; private set; }
    public bool CanManage { get; private set; }
    public bool CanConfigureCosting { get; private set; }
    public CompanyCostingPolicy? ActiveCostingPolicy { get; private set; }
    [BindProperty] public InventoryValuationMethod SelectedValuationMethod { get; set; } = InventoryValuationMethod.ActualLotCost;
    [BindProperty] public InventoryReportingFramework SelectedReportingFramework { get; set; } = InventoryReportingFramework.LocalGAAP;
    [BindProperty] public InventoryPickingMethod SelectedPickingMethod { get; set; } = InventoryPickingMethod.Manual;
    [BindProperty] public bool ManagementOnly { get; set; }
    [BindProperty] public ManufacturingCostRateType CostRateType { get; set; } = ManufacturingCostRateType.DirectLaborPerMinute;
    [BindProperty] public decimal CostRateValue { get; set; }
    [BindProperty] public string CostRateCurrency { get; set; } = "IRR";
    [BindProperty] public string CostRateEffectiveFrom { get; set; } = PersianDateFormatter.Today;
    public string? Notice { get; private set; }

    [BindProperty] public int ProductItemId { get; set; }
    [BindProperty] public string BomVersion { get; set; } = "1";
    [BindProperty] public decimal BomOutputQuantity { get; set; } = 1m;
    [BindProperty] public int ComponentItemId { get; set; }
    [BindProperty] public decimal ComponentQuantity { get; set; }
    [BindProperty] public decimal ScrapAllowancePercent { get; set; }
    [BindProperty] public int BomId { get; set; }
    [BindProperty] public int LineComponentItemId { get; set; }
    [BindProperty] public decimal LineQuantity { get; set; }
    [BindProperty] public decimal LineScrapPercent { get; set; }

    [BindProperty] public int OrderBomId { get; set; }
    [BindProperty] public decimal PlannedQuantity { get; set; }
    [BindProperty] public string PlannedStart { get; set; } = PersianDateFormatter.Today;

    [BindProperty] public long OrderId { get; set; }
    [BindProperty] public long LotId { get; set; }
    [BindProperty] public int IssueLocationId { get; set; }
    [BindProperty] public decimal IssueQuantity { get; set; }

    [BindProperty] public string OperationCode { get; set; } = "";
    [BindProperty] public string OperationName { get; set; } = "";
    [BindProperty] public int OperationSequence { get; set; } = 1;
    [BindProperty] public decimal PlannedMinutes { get; set; }
    [BindProperty] public decimal ActualMinutes { get; set; }
    [BindProperty] public decimal LaborMinutes { get; set; }
    [BindProperty] public decimal MachineMinutes { get; set; }
    [BindProperty] public decimal DowntimeMinutes { get; set; }
    [BindProperty] public decimal EnergyKwh { get; set; }
    [BindProperty] public decimal InputQuantity { get; set; }
    [BindProperty] public decimal GoodQuantity { get; set; }
    [BindProperty] public decimal ScrapQuantity { get; set; }
    [BindProperty] public decimal ReworkQuantity { get; set; }
    [BindProperty] public string? OperationNotes { get; set; }

    [BindProperty] public int OutputLocationId { get; set; }
    [BindProperty] public decimal OutputQuantity { get; set; }
    [BindProperty] public string OutputLotCode { get; set; } = "";

    [BindProperty] public ProductionCostCategory CostCategory { get; set; }
    [BindProperty] public decimal CostAmount { get; set; }
    [BindProperty] public string CostCurrency { get; set; } = "IRR";
    [BindProperty] public string CostDescription { get; set; } = "";

    [BindProperty] public string ActionTitle { get; set; } = "";
    [BindProperty] public long? ActionOrderId { get; set; }
    [BindProperty] public string RootCause { get; set; } = "";
    [BindProperty] public string CorrectiveActionText { get; set; } = "";
    [BindProperty] public string ActionOwnerUserId { get; set; } = "";
    [BindProperty] public string ActionDueAt { get; set; } = PersianDateFormatter.Format(DateTime.Today.AddDays(7));
    [BindProperty] public long VerifyActionId { get; set; }
    [BindProperty] public decimal EffectivenessScore { get; set; }
    [BindProperty] public string EffectivenessEvidence { get; set; } = "";

    public string CostRateName(ManufacturingCostRateType type) => type switch
    {
        ManufacturingCostRateType.DirectLaborPerMinute => "دستمزد مستقیم / دقیقه",
        ManufacturingCostRateType.MachinePerMinute => "کارکرد ماشین / دقیقه",
        ManufacturingCostRateType.EnergyPerKwh => "انرژی / kWh",
        ManufacturingCostRateType.DowntimePerMinute => "توقف ماشین / دقیقه",
        ManufacturingCostRateType.OverheadPercent => "درصد تخصیص سربار",
        _ => "نامشخص"
    };

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private static string ResolveStage(string? path) => (path ?? "").TrimEnd('/').ToLowerInvariant() switch

    {

        "/manufacturing/engineering" => "engineering",

        "/manufacturing/orders" => "orders",

        "/manufacturing/execution" => "execution",

        "/manufacturing/traceability" => "traceability",

        "/manufacturing/costing" => "costing",
        "/finance/costing" => "costing",

        "/manufacturing/improvement" => "improvement",

        _ => "dashboard"

    };



    private async Task<string?> RoleAsync()
    {
        if (CompanyId <= 0 || string.IsNullOrWhiteSpace(UserId)) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private async Task<bool> CanOperateAsync(string? role)
        => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "ProductionPlanner" or "WarehouseManager" or "WarehouseStaff" or "QualityManager" or "ProductionOperator" or "FinanceManager" or "CostAccountant";

    private async Task<bool> CanApproveAsync(string? role)
        => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager" or "QualityManager";

    private bool HasAnyCompanyRole(string? role, params string[] allowed)
        => User.IsInRole("SuperAdmin") || (role is not null && allowed.Contains(role, StringComparer.Ordinal));

    public async Task<IActionResult> OnGetAsync(string? lotCode = null)
    {
        var role = await RoleAsync();
        CurrentStage = ResolveStage(Request.Path.Value);
        AllowedStages = ManufacturingStageAccess.GetAllowedStages(role, User.IsInRole("SuperAdmin"));
        if (role is null || !await CanOperateAsync(role) || !AllowedStages.Contains(CurrentStage)) return Forbid();
        CanManage = await CanApproveAsync(role);
        CanConfigureCosting = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "FinanceManager";
        Notice = TempData["ManufacturingNotice"] as string;
        await LoadAsync();
        await LoadTraceabilityAsync(lotCode);
        return Page();
    }


    public async Task<IActionResult> OnPostSaveCostingPolicyAsync()
    {
        var role = await RoleAsync();
        if (role is not ("CompanyAdmin" or "FinanceManager") && !User.IsInRole("SuperAdmin")) return Forbid();
        if (!Enum.IsDefined(SelectedValuationMethod) || !Enum.IsDefined(SelectedReportingFramework) || !Enum.IsDefined(SelectedPickingMethod))
            return await InvalidAsync(role, "روش ارزش‌گذاری یا روش برداشت معتبر نیست.");
        var managementOnlyPolicy = ManagementOnly ||
            SelectedReportingFramework == InventoryReportingFramework.ManagementOnly;
        if (SelectedValuationMethod == InventoryValuationMethod.LIFO &&
            SelectedReportingFramework != InventoryReportingFramework.USGAAP && !managementOnlyPolicy)
            return await InvalidAsync(role, "LIFO برای گزارش مالی IFRS/استاندارد محلی بدون مجوز مشخص قابل انتخاب نیست؛ فقط در US GAAP یا گزارش مدیریتی مستقل فعال می‌شود.");
        if (SelectedReportingFramework == InventoryReportingFramework.ManagementOnly) ManagementOnly = true;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var active = await db.CompanyCostingPolicies.Where(x => x.CompanyId == CompanyId && x.IsActive).ToListAsync();
        foreach (var policy in active) policy.IsActive = false;
        db.CompanyCostingPolicies.Add(new CompanyCostingPolicy {
            ValuationMethod = SelectedValuationMethod,
            ReportingFramework = SelectedReportingFramework,
            PhysicalPickingMethod = SelectedPickingMethod,
            ManagementOnly = ManagementOnly,
            IsActive = true,
            EffectiveFromUtc = DateTime.UtcNow,
            ApprovedByUserId = UserId
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice("سیاست ارزش‌گذاری و روش برداشت برای شرکت فعال شد. از این تاریخ به بعد اعمال می‌شود و اسناد قبلی تغییر نمی‌کنند.");
    }

    public async Task<IActionResult> OnPostSaveCostRateAsync()
    {
        var role = await RoleAsync();
        if (role is not ("CompanyAdmin" or "FinanceManager") && !User.IsInRole("SuperAdmin")) return Forbid();
        CostRateCurrency = (CostRateCurrency ?? "").Trim().ToUpperInvariant();
        if (!Enum.IsDefined(CostRateType) || CostRateValue < 0 || (CostRateType != ManufacturingCostRateType.OverheadPercent && CostRateValue == 0) || CostRateValue > 999999999999m ||
            CostRateCurrency.Length != 3 || !CostRateCurrency.All(char.IsAsciiLetter) || !PersianDateParser.TryParseDate(CostRateEffectiveFrom, out var costRateDate) ||
            (CostRateType == ManufacturingCostRateType.OverheadPercent && CostRateValue > 1000m))
            return await InvalidAsync(role, "نوع نرخ، مبلغ، ارز یا تاریخ اثرگذاری معتبر نیست.");

        var effectiveFrom = DateTime.SpecifyKind(costRateDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        if (await db.ManufacturingCostRates.AnyAsync(x => x.CompanyId == CompanyId && x.RateType == CostRateType && x.EffectiveFromUtc == effectiveFrom))
            return await InvalidAsync(role, "برای این سرفصل در تاریخ انتخاب‌شده نرخ ثبت شده است؛ تاریخ جدید انتخاب کنید تا سابقه نرخ‌ها حفظ شود.");

        db.ManufacturingCostRates.Add(new ManufacturingCostRate
        {
            RateType = CostRateType,
            UnitRate = CostRateValue,
            CurrencyCode = CostRateCurrency,
            EffectiveFromUtc = effectiveFrom,
            CreatedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return RedirectNotice("نرخ هزینه با تاریخ اثرگذاری ثبت شد؛ نرخ‌های قبلی و اسناد تاریخی دست‌نخورده باقی ماندند.");
    }

    public async Task<IActionResult> OnPostCreateBomAsync()
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();
        BomVersion = (BomVersion ?? "").Trim();
        var product = await db.InventoryItems.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == ProductItemId && x.IsActive);
        var component = await db.InventoryItems.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == ComponentItemId && x.IsActive);
        if (product is null || component is null || product.Id == component.Id ||
            BomVersion.Length is < 1 or > 40 || BomOutputQuantity <= 0 ||
            ComponentQuantity <= 0 || ScrapAllowancePercent is < 0 or > 100)
            return await InvalidAsync(role, "مشخصات محصول، ماده، نسخه یا مقادیر فرمول معتبر نیست.");
        if (await db.ManufacturingBoms.AnyAsync(x => x.CompanyId == CompanyId && x.ProductItemId == product.Id && x.Version == BomVersion))
            return await InvalidAsync(role, "این نسخه از فرمول برای محصول قبلاً ثبت شده است.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var bom = new ManufacturingBom { ProductItemId = product.Id, Version = BomVersion, OutputQuantity = BomOutputQuantity, CreatedByUserId = UserId };
        db.ManufacturingBoms.Add(bom);
        await db.SaveChangesAsync();
        db.ManufacturingBomLines.Add(new ManufacturingBomLine { BomId = bom.Id, ComponentItemId = component.Id, QuantityPerOutput = ComponentQuantity, ScrapAllowancePercent = ScrapAllowancePercent, Sequence = 1 });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice($"فرمول ساخت نسخه {BomVersion} به‌صورت پیش‌نویس ثبت شد. برای مصرف در تولید باید تأیید شود.");
    }

    public async Task<IActionResult> OnPostAddBomLineAsync()
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();
        var bom = await db.ManufacturingBoms.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == BomId);
        var component = await db.InventoryItems.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == LineComponentItemId && x.IsActive);
        if (bom is null || bom.Status != ManufacturingBomStatus.Draft || component is null ||
            LineQuantity <= 0 || LineScrapPercent is < 0 or > 100)
            return await InvalidAsync(role, "فقط به فرمول پیش‌نویس می‌توان ماده معتبر اضافه کرد.");
        if (await db.ManufacturingBomLines.AnyAsync(x => x.CompanyId == CompanyId && x.BomId == bom.Id && x.ComponentItemId == component.Id))
            return await InvalidAsync(role, "این ماده قبلاً در فرمول ثبت شده است.");
        var sequence = await db.ManufacturingBomLines.Where(x => x.CompanyId == CompanyId && x.BomId == bom.Id).Select(x => (int?)x.Sequence).MaxAsync() ?? 0;
        db.ManufacturingBomLines.Add(new ManufacturingBomLine { BomId = bom.Id, ComponentItemId = component.Id, QuantityPerOutput = LineQuantity, ScrapAllowancePercent = LineScrapPercent, Sequence = sequence + 1 });
        await db.SaveChangesAsync();
        return RedirectNotice("ماده جدید به فرمول پیش‌نویس اضافه شد.");
    }

    public async Task<IActionResult> OnPostApproveBomAsync(int bomId)
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();
        var bom = await db.ManufacturingBoms.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == bomId);
        if (bom is null) return NotFound();
        var lines = await db.ManufacturingBomLines.Where(x => x.CompanyId == CompanyId && x.BomId == bom.Id).ToListAsync();
        if (bom.Status != ManufacturingBomStatus.Draft || lines.Count == 0 || lines.Any(x => x.QuantityPerOutput <= 0))
            return await InvalidAsync(role, "فرمول خالی یا نامعتبر قابل تأیید نیست.");
        // Prevent circular product recipes before approval.
        if (await HasBomCycleAsync(CompanyId, bom.ProductItemId, bom.Id, new HashSet<int>(), 0))
            return await InvalidAsync(role, "چرخه ارجاع در فرمول‌های چندسطحی شناسایی شد؛ تأیید ممکن نیست.");
        bom.Status = ManufacturingBomStatus.Approved;
        bom.ApprovedAtUtc = DateTime.UtcNow;
        bom.ApprovedByUserId = UserId;
        await db.SaveChangesAsync();
        return RedirectNotice("نسخه فرمول تأیید و برای دستورهای تولید قابل استفاده شد.");
    }

    private async Task<bool> HasBomCycleAsync(int companyId, int productItemId, int currentBomId, HashSet<int> visited, int depth)
    {
        if (depth > 20 || !visited.Add(productItemId)) return true;
        var componentIds = await db.ManufacturingBomLines.Where(x => x.CompanyId == companyId && x.BomId == currentBomId).Select(x => x.ComponentItemId).ToListAsync();
        foreach (var componentId in componentIds)
        {
            var childBom = await db.ManufacturingBoms.Where(x => x.CompanyId == companyId && x.ProductItemId == componentId && x.Status == ManufacturingBomStatus.Approved)
                .OrderByDescending(x => x.EffectiveFromUtc).ThenByDescending(x => x.Id).Select(x => (int?)x.Id).FirstOrDefaultAsync();
            if (childBom.HasValue && await HasBomCycleAsync(companyId, componentId, childBom.Value, visited, depth + 1)) return true;
            visited.Remove(componentId);
        }
        return false;
    }

    public async Task<IActionResult> OnPostCreateOrderAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "ProductionPlanner")) return Forbid();
        var bom = await db.ManufacturingBoms.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderBomId && x.Status == ManufacturingBomStatus.Approved);
        if (bom is null || PlannedQuantity <= 0 || PlannedQuantity > 999999999999m || !PersianDateParser.TryParseDate(PlannedStart, out var plannedStartDate))
            return await InvalidAsync(role, "دستور تولید فقط از فرمول تأییدشده و با مقدار برنامه معتبر ایجاد می‌شود.");
        var orderNumber = $"MO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..26].ToUpperInvariant();
        db.ProductionOrders.Add(new ProductionOrder { OrderNumber = orderNumber, BomId = bom.Id, ProductItemId = bom.ProductItemId, PlannedQuantity = PlannedQuantity, PlannedStartUtc = DateTime.SpecifyKind(plannedStartDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc), CreatedByUserId = UserId });
        await db.SaveChangesAsync();
        return RedirectNotice($"دستور تولید {orderNumber} ثبت شد.");
    }

    public async Task<IActionResult> OnPostCancelOrderAsync(long orderId)
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId);
        if (order is null) return NotFound();
        if (order.Status is not (ProductionOrderStatus.Planned or ProductionOrderStatus.Released))
            return await InvalidAsync(role, "Only a not-yet-started production order can be cancelled.");

        var hasExecution = await db.ProductionMaterialIssues.AnyAsync(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id) ||
            await db.ProductionOperationEntries.AnyAsync(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id) ||
            await db.ProductionOutputs.AnyAsync(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id);
        if (hasExecution)
            return await InvalidAsync(role, "This order has actual production activity; use a controlled corrective process instead of cancellation.");

        var reservations = await db.ProductionMaterialReservations
            .Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.Status == ProductionMaterialReservationStatus.Active)
            .ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var reservation in reservations)
        {
            reservation.Status = ProductionMaterialReservationStatus.Released;
            reservation.ReleasedAtUtc = now;
        }

        if (order.PlanningLineId.HasValue)
        {
            var line = await db.ProductionPlanningLines.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.PlanningLineId.Value);
            if (line is not null)
            {
                var demand = await db.ProductionDemands.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == line.DemandId);
                if (demand is not null)
                {
                    demand.PlannedQuantity = Math.Max(0m, demand.PlannedQuantity - line.PlannedQuantity);
                    demand.Status = demand.PlannedQuantity == 0m
                        ? ProductionDemandStatus.Open
                        : ProductionDemandStatus.PartiallyPlanned;
                }
            }
        }

        order.Status = ProductionOrderStatus.Cancelled;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice("Production order cancelled; unused material reservations have been released.");
    }

    public async Task<IActionResult> OnPostReserveManualMaterialAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "ProductionPlanner", "WarehouseManager", "WarehouseStaff"))
            return Forbid();
        if (IssueQuantity <= 0m || LotId <= 0 || IssueLocationId <= 0 || OrderId <= 0)
            return await InvalidAsync(role, "Choose a production order, released lot, active warehouse and positive quantity.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderId);
        var lot = await db.InventoryLots.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == LotId &&
            x.QualityStatus == InventoryLotQualityStatus.Released &&
            (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date));
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == IssueLocationId && x.IsActive);
        if (order is null || lot is null || location is null ||
            order.Status is not (ProductionOrderStatus.Planned or ProductionOrderStatus.Released))
            return await InvalidAsync(role, "The order, released lot or active warehouse is not valid.");

        var policy = await db.CompanyCostingPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.IsActive);
        if ((policy?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual) != InventoryPickingMethod.Manual)
            return await InvalidAsync(role, "Manual reservation is available only when the company's picking policy is Manual.");

        var required = await RequiredMaterialQuantityAsync(order.BomId, order.PlannedQuantity,
            lot.InventoryItemId, new HashSet<int>(), 0);
        if (required <= 0m)
            return await InvalidAsync(role, "The selected lot item is not a component of this order's approved BOM.");

        var issued = await db.ProductionMaterialIssues.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id &&
            x.ComponentItemId == lot.InventoryItemId).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var activeForOrder = await db.ProductionMaterialReservations.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id &&
            x.ComponentItemId == lot.InventoryItemId && x.Status == ProductionMaterialReservationStatus.Active)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var remainingNeed = required - issued - activeForOrder;
        if (IssueQuantity > remainingNeed)
            return await InvalidAsync(role, $"Requested reservation exceeds remaining requirement ({Math.Max(0m, remainingNeed):N3}).");

        var movements = await db.InventoryMovements.Where(x => x.CompanyId == CompanyId && x.InventoryLotId == lot.Id &&
            x.WarehouseLocationId == location.Id).ToListAsync();
        var balance = movements.Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease
            ? x.Quantity : -x.Quantity);
        var reserved = await db.ProductionMaterialReservations.Where(x => x.CompanyId == CompanyId && x.InventoryLotId == lot.Id &&
            x.WarehouseLocationId == location.Id && x.Status == ProductionMaterialReservationStatus.Active)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var available = balance - reserved;
        if (IssueQuantity > available)
            return await InvalidAsync(role, $"Lot free balance is insufficient. Available: {Math.Max(0m, available):N3}.");

        var existing = await db.ProductionMaterialReservations.SingleOrDefaultAsync(x => x.CompanyId == CompanyId &&
            x.ProductionOrderId == order.Id && x.ComponentItemId == lot.InventoryItemId &&
            x.InventoryLotId == lot.Id && x.WarehouseLocationId == location.Id);
        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            if (existing.Status == ProductionMaterialReservationStatus.Consumed)
                return await InvalidAsync(role, "This lot allocation was already consumed; use a new lot allocation.");
            existing.Quantity = existing.Status == ProductionMaterialReservationStatus.Active
                ? existing.Quantity + IssueQuantity : IssueQuantity;
            existing.Status = ProductionMaterialReservationStatus.Active;
            existing.ReservedAtUtc = now;
            existing.ReleasedAtUtc = null;
            existing.ConsumedAtUtc = null;
        }
        else
        {
            db.ProductionMaterialReservations.Add(new ProductionMaterialReservation
            {
                CompanyId = CompanyId,
                ProductionOrderId = order.Id,
                ComponentItemId = lot.InventoryItemId,
                InventoryLotId = lot.Id,
                WarehouseLocationId = location.Id,
                Quantity = IssueQuantity,
                Status = ProductionMaterialReservationStatus.Active,
                CreatedByUserId = UserId,
                ReservedAtUtc = now
            });
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice("Manual lot reservation saved.");
    }

    public async Task<IActionResult> OnPostReleaseOrderAsync(long orderId)
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId);
        if (order is null) return NotFound();
        var bom = await db.ManufacturingBoms.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.BomId && x.Status == ManufacturingBomStatus.Approved);
        if (order.Status != ProductionOrderStatus.Planned || bom is null)
            return await InvalidAsync(role, "فقط دستور برنامه‌ریزی‌شده با فرمول تأییدشده قابل آزادسازی است.");
        if (order.PlanningLineId.HasValue)
        {
            var materialRequirements = await db.ProductionMaterialRequirements
                .Where(x => x.CompanyId == CompanyId && x.PlanningLineId == order.PlanningLineId.Value)
                .GroupBy(x => x.ComponentItemId)
                .Select(g => new { ComponentItemId = g.Key, Required = g.Sum(x => x.GrossRequirement) })
                .ToListAsync();
            if (materialRequirements.Count == 0)
                return await InvalidAsync(role, "Planning order has no material requirements; recalculate and validate MRP before release.");

            foreach (var requirement in materialRequirements)
            {
                var reserved = await db.ProductionMaterialReservations
                    .Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.ComponentItemId == requirement.ComponentItemId &&
                        x.Status == ProductionMaterialReservationStatus.Active)
                    .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
                var issued = await db.ProductionMaterialIssues
                    .Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.ComponentItemId == requirement.ComponentItemId)
                    .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
                if (reserved + issued < requirement.Required)
                    return await InvalidAsync(role, $"Material reservation incomplete for item {requirement.ComponentItemId}. Required: {requirement.Required:N3}; reserved/issued: {reserved + issued:N3}.");
            }
        }

        order.Status = ProductionOrderStatus.Released;
        await db.SaveChangesAsync();
                await tx.CommitAsync();
        return RedirectNotice("دستور تولید برای اجرا آزاد شد.");
    }


    private async Task<decimal> RequiredMaterialQuantityAsync(int bomId, decimal requestedOutput, int componentItemId, HashSet<int> productPath, int depth)
    {
        if (depth > 20) throw new InvalidOperationException("Manufacturing BOM nesting exceeds the supported safe depth.");
        var bom = await db.ManufacturingBoms.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == bomId && x.Status == ManufacturingBomStatus.Approved)
            ?? throw new InvalidOperationException("An approved BOM version is required for material explosion.");
        if (!productPath.Add(bom.ProductItemId))
            throw new InvalidOperationException("A circular manufacturing BOM was detected.");
        var lines = await db.ManufacturingBomLines.Where(x => x.CompanyId == CompanyId && x.BomId == bom.Id).OrderBy(x => x.Sequence).ToListAsync();
        var required = 0m;
        foreach (var line in lines)
        {
            var lineNeed = requestedOutput / bom.OutputQuantity * line.QuantityPerOutput * (1m + line.ScrapAllowancePercent / 100m);
            if (line.ComponentItemId == componentItemId)
            {
                required += lineNeed;
                continue;
            }
            var childBomId = await db.ManufacturingBoms
                .Where(x => x.CompanyId == CompanyId && x.ProductItemId == line.ComponentItemId && x.Status == ManufacturingBomStatus.Approved)
                .OrderByDescending(x => x.EffectiveFromUtc).ThenByDescending(x => x.Id)
                .Select(x => (int?)x.Id).FirstOrDefaultAsync();
            if (childBomId.HasValue)
                required += await RequiredMaterialQuantityAsync(childBomId.Value, lineNeed, componentItemId, productPath, depth + 1);
        }
        productPath.Remove(bom.ProductItemId);
        return required;
    }

    public async Task<IActionResult> OnPostIssueMaterialAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "ProductionPlanner", "WarehouseManager", "WarehouseStaff")) return Forbid();
        if (IssueQuantity <= 0 || IssueQuantity > 999999999999m || IssueLocationId <= 0)
            return await InvalidAsync(role, "مقدار یا محل انبار معتبر نیست.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderId);
        var lot = await db.InventoryLots.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == LotId &&
            x.QualityStatus == InventoryLotQualityStatus.Released &&
            (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date));
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == IssueLocationId && x.IsActive);
        if (order is null || lot is null || location is null || order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress))
            return await InvalidAsync(role, "دستور فعال، بچ آزادشده یا محل انبار معتبر نیست.");
        var plannedNeed = await RequiredMaterialQuantityAsync(order.BomId, order.PlannedQuantity, lot.InventoryItemId, new HashSet<int>(), 0);
        var alreadyIssued = await db.ProductionMaterialIssues.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.ComponentItemId == lot.InventoryItemId).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        if (alreadyIssued + IssueQuantity > plannedNeed)
            return await InvalidAsync(role, $"مصرف از نیاز مجاز فرمول چندسطحی بیشتر است. نیاز مجاز: {plannedNeed:N3}.");
        var todayUtc = DateTime.UtcNow.Date;
        var itemLots = await db.InventoryLots.Where(x => x.CompanyId == CompanyId && x.InventoryItemId == lot.InventoryItemId && x.QualityStatus == InventoryLotQualityStatus.Released && (x.ExpiryDate == null || x.ExpiryDate >= todayUtc)).ToListAsync();
        var itemMovements = await db.InventoryMovements.Where(x => x.CompanyId == CompanyId && x.InventoryItemId == lot.InventoryItemId && x.InventoryLotId != null).ToListAsync();
        decimal BalanceForLot(long lotId, int? locationId = null) => itemMovements
            .Where(x => x.InventoryLotId == lotId && (!locationId.HasValue || x.WarehouseLocationId == locationId.Value))
            .Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease ? x.Quantity : -x.Quantity);
        var locationBalance = BalanceForLot(lot.Id, location.Id);
        var activeReservationsForLotLocation = await db.ProductionMaterialReservations
            .Where(x => x.CompanyId == CompanyId && x.ComponentItemId == lot.InventoryItemId && x.WarehouseLocationId == location.Id &&
                x.Status == ProductionMaterialReservationStatus.Active)
            .ToListAsync();
        var ownReservedQuantity = activeReservationsForLotLocation
            .Where(x => x.ProductionOrderId == order.Id && x.ComponentItemId == lot.InventoryItemId)
            .Sum(x => x.Quantity);
        var ownReservedForComponent = await db.ProductionMaterialReservations
            .Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.ComponentItemId == lot.InventoryItemId &&
                x.Status == ProductionMaterialReservationStatus.Active)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        if (ownReservedForComponent > 0m && IssueQuantity > ownReservedQuantity)
            return await InvalidAsync(role, "Issue from the order's reserved lot allocation only; reserve the selected lot before issuing it.");
        var reservedByOtherOrders = activeReservationsForLotLocation
            .Where(x => x.InventoryLotId == lot.Id && x.ProductionOrderId != order.Id)
            .Sum(x => x.Quantity);
        var freeUnreservedBalance = Math.Max(0m, locationBalance - reservedByOtherOrders - ownReservedQuantity);
        if (IssueQuantity > freeUnreservedBalance + ownReservedQuantity)
            return await InvalidAsync(role, $"Insufficient free lot balance after production reservations. Available: {freeUnreservedBalance + ownReservedQuantity:N3}.");
        var policy = await db.CompanyCostingPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.IsActive);
        var valuationMethod = policy?.ValuationMethod ?? InventoryValuationMethod.ActualLotCost;
        var pickingMethod = policy?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual;
        var availableAtLocation = itemLots.Select(x => new { Lot = x, Balance = BalanceForLot(x.Id, location.Id) - activeReservationsForLotLocation.Where(r => r.InventoryLotId == x.Id && r.ProductionOrderId != order.Id).Sum(r => r.Quantity) })
            .Where(x => x.Balance > 0).ToList();
        if (pickingMethod == InventoryPickingMethod.FIFO)
        {
            var firstLot = availableAtLocation.OrderBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id).FirstOrDefault()?.Lot.Id;
            if (firstLot != lot.Id) return await InvalidAsync(role, "روش برداشت فیزیکی FIFO است؛ ابتدا باید قدیمی‌ترین بچ قابل‌مصرف در همین محل برداشت شود.");
        }
        else if (pickingMethod == InventoryPickingMethod.FEFO)
        {
            var firstLot = availableAtLocation.OrderBy(x => x.Lot.ExpiryDate ?? DateTime.MaxValue).ThenBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id).FirstOrDefault()?.Lot.Id;
            if (firstLot != lot.Id) return await InvalidAsync(role, "روش برداشت فیزیکی FEFO است؛ ابتدا باید بچ با نزدیک‌ترین تاریخ انقضا برداشت شود.");
        }
        var costLayers = itemLots.Select(x => new InventoryCostLayer(x.Id, BalanceForLot(x.Id), x.UnitCost, x.CurrencyCode, x.ReceivedAtUtc, x.ExpiryDate))
            .Where(x => x.AvailableQuantity > 0).ToList();
        InventoryIssueCost valuation;
        try { valuation = InventoryValuationCalculator.Calculate(costLayers, IssueQuantity, valuationMethod, lot.Id); }
        catch (InvalidOperationException ex) { return await InvalidAsync(role, ex.Message); }
        var now = DateTime.UtcNow;
        db.InventoryMovements.Add(new InventoryMovement { InventoryItemId = lot.InventoryItemId, WarehouseLocationId = location.Id, InventoryLotId = lot.Id, Type = InventoryMovementType.Issue, Quantity = IssueQuantity, ReferenceNumber = $"MO-{order.OrderNumber}", Notes = "مصرف مواد برای دستور تولید", CreatedByUserId = UserId, OccurredAtUtc = now });
        db.ProductionMaterialIssues.Add(new ProductionMaterialIssue { ProductionOrderId = order.Id, ComponentItemId = lot.InventoryItemId, InventoryLotId = lot.Id, Quantity = IssueQuantity, UnitCostSnapshot = valuation.UnitCost, ExtendedCost = valuation.ExtendedCost, CurrencyCode = valuation.CurrencyCode, ValuationMethod = valuationMethod, ValuationLayerDetailsJson = JsonSerializer.Serialize(valuation.Allocations), IssuedByUserId = UserId, IssuedAtUtc = now, ReferenceNumber = order.OrderNumber });
        var remainingToConsume = Math.Min(IssueQuantity, ownReservedQuantity);
        foreach (var reservation in activeReservationsForLotLocation
            .Where(x => x.ProductionOrderId == order.Id && x.ComponentItemId == lot.InventoryItemId)
            .OrderBy(x => x.ReservedAtUtc).ThenBy(x => x.Id))
        {
            if (remainingToConsume <= 0m) break;
            var consumed = Math.Min(remainingToConsume, reservation.Quantity);
            remainingToConsume -= consumed;
            if (consumed == reservation.Quantity)
            {
                reservation.Status = ProductionMaterialReservationStatus.Consumed;
                reservation.ConsumedAtUtc = now;
            }
            else
            {
                reservation.Quantity -= consumed;
            }
        }
        order.Status = ProductionOrderStatus.InProgress;
        order.StartedAtUtc ??= now;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice("مصرف بچ به دستور تولید ثبت شد و موجودی انبار به‌روزرسانی شد.");
    }

    public async Task<IActionResult> OnPostRecordOperationAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "ProductionOperator")) return Forbid();
        OperationCode = (OperationCode ?? "").Trim().ToUpperInvariant();
        OperationName = (OperationName ?? "").Trim();
        OperationNotes = string.IsNullOrWhiteSpace(OperationNotes) ? null : OperationNotes.Trim();
        if (OperationCode.Length is < 1 or > 40 || OperationName.Length is < 2 or > 120 ||
            OperationSequence < 1 || PlannedMinutes < 0 || ActualMinutes < 0 || LaborMinutes < 0 || MachineMinutes < 0 || DowntimeMinutes < 0 ||
            EnergyKwh < 0 || InputQuantity <= 0 || GoodQuantity < 0 || ScrapQuantity < 0 || ReworkQuantity < 0 ||
            GoodQuantity + ScrapQuantity + ReworkQuantity > InputQuantity || OperationNotes is { Length: > 1000 })
            return await InvalidAsync(role, "اطلاعات عملیات یا تراز مقدار ورودی و خروجی معتبر نیست.");
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var effectiveRateHistory = await db.ManufacturingCostRates.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.EffectiveFromUtc <= now).OrderByDescending(x => x.EffectiveFromUtc).ToListAsync();
        var effectiveRates = effectiveRateHistory.GroupBy(x => x.RateType).Select(x => x.First()).ToArray();
        IReadOnlyList<ManufacturingOperationCostLine> operationCosts;
        try
        {
            operationCosts = ManufacturingCostCalculator.Calculate(
                new ManufacturingOperationCostInput(LaborMinutes, MachineMinutes, DowntimeMinutes, EnergyKwh),
                effectiveRates, OperationCode, OperationName);
        }
        catch (InvalidOperationException ex) { return await InvalidAsync(role, ex.Message); }
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderId && x.Status == ProductionOrderStatus.InProgress);
        if (order is null) return await InvalidAsync(role, "فقط دستور در حال اجرا عملیات می‌پذیرد.");
        var priorSequence = await db.ProductionOperationEntries.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id).Select(x => (int?)x.Sequence).MaxAsync() ?? 0;
        if (OperationSequence < priorSequence || OperationSequence > priorSequence + 1)
            return await InvalidAsync(role, "ترتیب عملیات باید پیوسته باشد؛ مرحله قبلی را تکمیل کنید.");
        var stageEntries = await db.ProductionOperationEntries.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.Sequence == OperationSequence).ToListAsync();
        var alreadyProcessed = stageEntries.Sum(x => x.InputQuantity);
        if (OperationSequence > 1)
        {
            var priorOutput = await db.ProductionOperationEntries.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id && x.Sequence == OperationSequence - 1)
                .SumAsync(x => (decimal?)(x.GoodQuantity + x.ReworkQuantity)) ?? 0m;
            if (InputQuantity + alreadyProcessed > priorOutput)
                return await InvalidAsync(role, $"ورودی این مرحله از خروجی قابل‌دسترس مرحله قبل بیشتر است. مقدار قابل پردازش: {Math.Max(0m, priorOutput - alreadyProcessed):N3}.");
        }
        else if (InputQuantity + alreadyProcessed > order.PlannedQuantity)
        {
            return await InvalidAsync(role, $"ورودی مرحله اول از مقدار برنامه‌ریزی‌شده دستور بیشتر است. سقف مجاز: {Math.Max(0m, order.PlannedQuantity - alreadyProcessed):N3}.");
        }
        var operation = new ProductionOperationEntry {
            ProductionOrderId = order.Id, OperationCode = OperationCode, OperationName = OperationName, Sequence = OperationSequence,
            PlannedMinutes = PlannedMinutes, ActualMinutes = ActualMinutes, LaborMinutes = LaborMinutes, MachineMinutes = MachineMinutes,
            DowntimeMinutes = DowntimeMinutes, EnergyKwh = EnergyKwh, InputQuantity = InputQuantity, GoodQuantity = GoodQuantity,
            ScrapQuantity = ScrapQuantity, ReworkQuantity = ReworkQuantity, Notes = OperationNotes, RecordedByUserId = UserId,
            StartedAtUtc = now.AddMinutes(-(double)ActualMinutes), CompletedAtUtc = now
        };
        db.ProductionOperationEntries.Add(operation);
        if (OperationSequence > priorSequence)
        {
            order.GoodQuantity = GoodQuantity;
            order.ScrapQuantity = ScrapQuantity;
            order.ReworkQuantity = ReworkQuantity;
        }
        else
        {
            order.GoodQuantity += GoodQuantity;
            order.ScrapQuantity += ScrapQuantity;
            order.ReworkQuantity += ReworkQuantity;
        }
        await db.SaveChangesAsync();
        foreach (var cost in operationCosts)
        {
            db.ProductionCostEntries.Add(new ProductionCostEntry
            {
                ProductionOrderId = order.Id,
                SourceOperationEntryId = operation.Id,
                CostRateId = cost.CostRateId,
                Category = cost.Category,
                Amount = cost.Amount,
                QuantitySnapshot = cost.Quantity,
                UnitRateSnapshot = cost.UnitRate,
                CurrencyCode = cost.CurrencyCode,
                Description = cost.Description,
                RecordedByUserId = UserId,
                OccurredAtUtc = now
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice($"عملیات و {operationCosts.Count} ردیف هزینه خودکار (دستمزد، ماشین، توقف، انرژی و سربار) با نرخ‌های زمان ثبت ذخیره شد.");
    }

    public async Task<IActionResult> OnPostRecordOutputAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "WarehouseManager", "QualityManager")) return Forbid();
        OutputLotCode = (OutputLotCode ?? "").Trim().ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderId && x.Status == ProductionOrderStatus.InProgress);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OutputLocationId && x.IsActive);
        if (order is null || location is null || OutputQuantity <= 0 || OutputLotCode.Length is < 2 or > 48)
            return await InvalidAsync(role, "دستور، محل انبار یا مشخصات بچ محصول نهایی معتبر نیست.");
        if (await db.InventoryLots.AnyAsync(x => x.CompanyId == CompanyId && x.LotCode == OutputLotCode))
            return await InvalidAsync(role, "شناسه بچ محصول نهایی تکراری است.");
        var existingOutput = await db.ProductionOutputs.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        if (existingOutput + OutputQuantity > order.GoodQuantity)
            return await InvalidAsync(role, "مقدار محصول نهایی نمی‌تواند از محصول سالم ثبت‌شده در عملیات بیشتر باشد.");
        var now = DateTime.UtcNow;
        var lot = new InventoryLot { InventoryItemId = order.ProductItemId, LotCode = OutputLotCode, SupplierName = "تولید داخلی", SupplierLotCode = order.OrderNumber, ReceivingDocumentNumber = order.OrderNumber, ReceivedAtUtc = now, QualityStatus = InventoryLotQualityStatus.Quarantined, CreatedByUserId = UserId, CreatedAtUtc = now };
        db.InventoryLots.Add(lot);
        await db.SaveChangesAsync();
        db.InventoryMovements.Add(new InventoryMovement { InventoryItemId = order.ProductItemId, WarehouseLocationId = location.Id, InventoryLotId = lot.Id, Type = InventoryMovementType.Receipt, Quantity = OutputQuantity, ReferenceNumber = order.OrderNumber, Notes = "رسید محصول تولیدشده؛ تا تأیید کیفیت قرنطینه است.", CreatedByUserId = UserId, OccurredAtUtc = now });
        db.ProductionOutputs.Add(new ProductionOutput { ProductionOrderId = order.Id, FinishedLotId = lot.Id, Quantity = OutputQuantity, ProducedAtUtc = now, RecordedByUserId = UserId });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice($"بچ محصول نهایی {OutputLotCode} ثبت شد و تا کنترل کیفیت قرنطینه است.");
    }

    public async Task<IActionResult> OnPostCompleteOrderAsync(long orderId)
    {
        var role = await RoleAsync();
        if (role is null || !await CanApproveAsync(role)) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId);
        if (order is null) return NotFound();
        var outputs = await db.ProductionOutputs.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id).ToListAsync();
        if (order.Status != ProductionOrderStatus.InProgress || outputs.Count == 0 ||
            outputs.Sum(x => x.Quantity) != order.GoodQuantity)
            return await InvalidAsync(role, "بستن دستور ممکن نیست؛ مقدار محصول نهایی باید دقیقاً با محصول سالم ثبت‌شده برابر باشد.");
        var outputLotIds = outputs.Select(x => x.FinishedLotId).ToArray();
        var allReleased = await db.InventoryLots.Where(x => x.CompanyId == CompanyId && outputLotIds.Contains(x.Id)).AllAsync(x => x.QualityStatus == InventoryLotQualityStatus.Released);
        if (!allReleased) return await InvalidAsync(role, "همه بچ‌های محصول نهایی باید ابتدا توسط کنترل کیفیت آزاد شوند.");
        var materialIssues = await db.ProductionMaterialIssues.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id).ToListAsync();
        var otherCosts = await db.ProductionCostEntries.Where(x => x.CompanyId == CompanyId && x.ProductionOrderId == order.Id).ToListAsync();
        var currencies = materialIssues.Select(x => x.CurrencyCode).Concat(otherCosts.Select(x => x.CurrencyCode)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (currencies.Count > 1) return await InvalidAsync(role, "بستن دستور نیازمند یکسان‌سازی ارز هزینه‌هاست؛ تبدیل ارز باید با نرخ مصوب ثبت شود.");
        var totalActualCost = materialIssues.Sum(x => x.ExtendedCost) + otherCosts.Sum(x => x.Amount);
        var unitCost = order.GoodQuantity > 0 ? decimal.Round(totalActualCost / order.GoodQuantity, 6, MidpointRounding.AwayFromZero) : 0m;
        var currency = currencies.SingleOrDefault() ?? "IRR";
        var finishedLots = await db.InventoryLots.Where(x => x.CompanyId == CompanyId && outputLotIds.Contains(x.Id)).ToListAsync();
        foreach (var finishedLot in finishedLots) { finishedLot.UnitCost = unitCost; finishedLot.CurrencyCode = currency; }
        order.Status = ProductionOrderStatus.Completed;
        order.CompletedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectNotice("دستور تولید پس از تطبیق مقدار و آزادسازی کیفیت بسته شد.");
    }

    public async Task<IActionResult> OnPostAddCostAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "FinanceManager", "CostAccountant")) return Forbid();
        CostCurrency = (CostCurrency ?? "").Trim().ToUpperInvariant();
        CostDescription = (CostDescription ?? "").Trim();
        var order = await db.ProductionOrders.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == OrderId);
        if (order is null || order.Status is ProductionOrderStatus.Completed or ProductionOrderStatus.Cancelled ||
            CostAmount <= 0 || CostAmount > 999999999999999m || CostCurrency.Length != 3 ||
            !CostCurrency.All(char.IsAsciiLetter) || CostDescription.Length is < 2 or > 300 ||
            !Enum.IsDefined(CostCategory))
            return await InvalidAsync(role, "سرفصل یا مبلغ هزینه معتبر نیست.");
        db.ProductionCostEntries.Add(new ProductionCostEntry { ProductionOrderId = order.Id, Category = CostCategory, Amount = CostAmount, CurrencyCode = CostCurrency, Description = CostDescription, RecordedByUserId = UserId });
        await db.SaveChangesAsync();
        return RedirectNotice("هزینه واقعی در سرفصل انتخاب‌شده به دستور تولید پیوست شد.");
    }

    public async Task<IActionResult> OnPostCreateActionAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "ProductionManager", "QualityManager")) return Forbid();
        ActionTitle = (ActionTitle ?? "").Trim();
        RootCause = (RootCause ?? "").Trim();
        CorrectiveActionText = (CorrectiveActionText ?? "").Trim();
        ActionOwnerUserId = (ActionOwnerUserId ?? "").Trim();
        if (ActionTitle.Length is < 3 or > 200 || RootCause.Length is < 5 or > 2000 ||
            CorrectiveActionText.Length is < 5 or > 2000 || ActionOwnerUserId.Length is < 1 or > 450 || !PersianDateParser.TryParseDate(ActionDueAt, out var actionDueDate))
            return await InvalidAsync(role, "عنوان، علت ریشه‌ای، اقدام، مسئول یا موعد معتبر نیست.");
        var ownerExists = await db.CompanyMemberships.AnyAsync(x => x.CompanyId == CompanyId && x.UserId == ActionOwnerUserId && x.IsActive);
        if (!ownerExists) return await InvalidAsync(role, "مسئول انتخاب‌شده عضو فعال شرکت نیست.");
        if (ActionOrderId.HasValue && !await db.ProductionOrders.AnyAsync(x => x.CompanyId == CompanyId && x.Id == ActionOrderId.Value))
            return await InvalidAsync(role, "دستور تولید مرتبط در شرکت فعال وجود ندارد.");
        db.ManufacturingCorrectiveActions.Add(new ManufacturingCorrectiveAction { ProductionOrderId = ActionOrderId, Title = ActionTitle, RootCause = RootCause, CorrectiveAction = CorrectiveActionText, OwnerUserId = ActionOwnerUserId, DueAtUtc = DateTime.SpecifyKind(actionDueDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc), Status = CorrectiveActionStatus.Open });
        await db.SaveChangesAsync();
        return RedirectNotice("اقدام اصلاحی ثبت و برای مسئول تعیین‌شده پیگیری‌پذیر شد.");
    }


    public async Task<IActionResult> OnPostUpdateActionStatusAsync(long actionId, CorrectiveActionStatus status)
    {
        var role = await RoleAsync();
        if (role is null || !await CanOperateAsync(role)) return Forbid();
        if (status is not (CorrectiveActionStatus.InProgress or CorrectiveActionStatus.PendingEffectiveness))
            return await InvalidAsync(role, "وضعیت درخواستی مجاز نیست.");
        var action = await db.ManufacturingCorrectiveActions.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == actionId);
        if (action is null) return NotFound();
        var isOwner = action.OwnerUserId == UserId;
        if (!isOwner && !await CanApproveAsync(role)) return Forbid();
        if (status == CorrectiveActionStatus.InProgress && action.Status != CorrectiveActionStatus.Open)
            return await InvalidAsync(role, "فقط اقدام باز را می‌توان به وضعیت در حال انجام برد.");
        if (status == CorrectiveActionStatus.PendingEffectiveness && action.Status != CorrectiveActionStatus.InProgress)
            return await InvalidAsync(role, "فقط اقدام در حال انجام پس از اجرا به ارزیابی اثربخشی می‌رود.");
        action.Status = status;
        await db.SaveChangesAsync();
        return RedirectNotice(status == CorrectiveActionStatus.InProgress ? "اقدام به مسئول واگذار و در حال اجرا شد." : "اقدام برای ارزیابی اثربخشی آماده شد.");
    }

    public async Task<IActionResult> OnPostVerifyEffectivenessAsync()
    {
        var role = await RoleAsync();
        if (!HasAnyCompanyRole(role, "CompanyAdmin", "QualityManager")) return Forbid();
        EffectivenessEvidence = (EffectivenessEvidence ?? "").Trim();
        var action = await db.ManufacturingCorrectiveActions.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == VerifyActionId);
        if (action is null) return NotFound();
        if (action.Status is not (CorrectiveActionStatus.InProgress or CorrectiveActionStatus.PendingEffectiveness) ||
            EffectivenessScore is < 0 or > 100 || EffectivenessEvidence.Length is < 10 or > 2000)
            return await InvalidAsync(role, "برای ارزیابی اثربخشی باید اقدام در جریان باشد، امتیاز ۰ تا ۱۰۰ و شواهد ثبت شود.");
        action.EffectivenessScore = EffectivenessScore;
        action.EffectivenessEvidence = EffectivenessEvidence;
        action.EffectivenessVerifiedAtUtc = DateTime.UtcNow;
        action.VerifiedByUserId = UserId;
        action.Status = EffectivenessScore >= 80 ? CorrectiveActionStatus.Effective : CorrectiveActionStatus.Ineffective;
        await db.SaveChangesAsync();
        return RedirectNotice(action.Status == CorrectiveActionStatus.Effective ? "اثربخشی اقدام تأیید شد." : "اقدام اثربخش نیست؛ باید بازنگری و دوباره اجرا شود.");
    }

    private async Task<IActionResult> InvalidAsync(string? role, string message)
    {
        CurrentStage = ResolveStage(Request.Path.Value);
        AllowedStages = ManufacturingStageAccess.GetAllowedStages(role, User.IsInRole("SuperAdmin"));
        ModelState.AddModelError(string.Empty, message);
        CanManage = await CanApproveAsync(role);
        CanConfigureCosting = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "FinanceManager";
        await LoadAsync();
        return Page();
    }

    private IActionResult RedirectNotice(string message)
    {
        TempData["ManufacturingNotice"] = message;
        return RedirectToPage();
    }


    private async Task LoadTraceabilityAsync(string? lotCode)
    {
        TraceabilityLotCode = (lotCode ?? "").Trim().ToUpperInvariant();
        if (TraceabilityLotCode.Length == 0) return;
        if (TraceabilityLotCode.Length > 48)
        {
            TraceabilityMessage = "شناسه بچ حداکثر ۴۸ نویسه است.";
            return;
        }

        var lot = await db.InventoryLots.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.LotCode == TraceabilityLotCode);
        if (lot is null)
        {
            TraceabilityMessage = "بچ موردنظر در شرکت فعال پیدا نشد.";
            return;
        }

        TraceabilityItemName = await db.InventoryItems.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Id == lot.InventoryItemId)
            .Select(x => x.Name).SingleOrDefaultAsync();
        TraceabilityLotStatus = lot.QualityStatus.ToString();

        // Walk the complete lot/order graph in both directions. A finished lot can become
        // a component in a later order, so a one-order lookup is not sufficient genealogy.
        const int maxRelatedOrders = 1500;
        const int maxRelatedLots = 1800;
        var relatedOrderIds = new HashSet<long>();
        var relatedLotIds = new HashSet<long> { lot.Id };
        var frontierLotIds = new HashSet<long> { lot.Id };
        var truncated = false;

        while (frontierLotIds.Count > 0)
        {
            var currentLotIds = frontierLotIds.ToArray();
            frontierLotIds.Clear();

            var consumingOrders = await db.ProductionMaterialIssues.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && currentLotIds.Contains(x.InventoryLotId))
                .Select(x => x.ProductionOrderId).Distinct().ToListAsync();
            var producingOrders = await db.ProductionOutputs.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && currentLotIds.Contains(x.FinishedLotId))
                .Select(x => x.ProductionOrderId).Distinct().ToListAsync();

            var newlyFoundOrderList = new List<long>();
            foreach (var candidateOrderId in consumingOrders.Concat(producingOrders).Distinct())
            {
                if (relatedOrderIds.Contains(candidateOrderId)) continue;
                if (relatedOrderIds.Count >= maxRelatedOrders)
                {
                    truncated = true;
                    break;
                }
                relatedOrderIds.Add(candidateOrderId);
                newlyFoundOrderList.Add(candidateOrderId);
            }
            if (truncated) break;
            var newlyFoundOrders = newlyFoundOrderList.ToArray();
            if (newlyFoundOrders.Length == 0) continue;

            var componentLotIds = await db.ProductionMaterialIssues.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && newlyFoundOrders.Contains(x.ProductionOrderId))
                .Select(x => x.InventoryLotId).Distinct().ToListAsync();
            var finishedLotIds = await db.ProductionOutputs.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && newlyFoundOrders.Contains(x.ProductionOrderId))
                .Select(x => x.FinishedLotId).Distinct().ToListAsync();

            foreach (var relatedLotId in componentLotIds.Concat(finishedLotIds))
            {
                if (!relatedLotIds.Add(relatedLotId)) continue;
                if (relatedLotIds.Count > maxRelatedLots)
                {
                    truncated = true;
                    break;
                }
                frontierLotIds.Add(relatedLotId);
            }
            if (truncated) break;
        }

        if (relatedOrderIds.Count == 0)
        {
            TraceabilityMessage = "این بچ هنوز به دستور تولیدی متصل نشده است؛ رسید انبار و وضعیت کنترل کیفیت آن قابل مشاهده است.";
            return;
        }

        var orderIds = relatedOrderIds.ToArray();
        var materialRows = await (from issue in db.ProductionMaterialIssues.AsNoTracking()
                                  join order in db.ProductionOrders.AsNoTracking() on issue.ProductionOrderId equals order.Id
                                  join item in db.InventoryItems.AsNoTracking() on issue.ComponentItemId equals item.Id
                                  join sourceLot in db.InventoryLots.AsNoTracking() on issue.InventoryLotId equals sourceLot.Id
                                  where issue.CompanyId == CompanyId && order.CompanyId == CompanyId && item.CompanyId == CompanyId && lot.CompanyId == CompanyId && orderIds.Contains(issue.ProductionOrderId)
                                  orderby issue.IssuedAtUtc
                                  select new TraceabilityRow(
                                      issue.InventoryLotId == lot.Id ? "بچ مورد جست‌وجو؛ مصرف‌شده" : "ماده اولیه مرتبط در زنجیره",
                                      order.OrderNumber, sourceLot.LotCode, item.Name, issue.Quantity, issue.IssuedAtUtc))
                                  .Take(2000).ToListAsync();

        var outputRows = await (from output in db.ProductionOutputs.AsNoTracking()
                                join order in db.ProductionOrders.AsNoTracking() on output.ProductionOrderId equals order.Id
                                join finishedLot in db.InventoryLots.AsNoTracking() on output.FinishedLotId equals finishedLot.Id
                                join item in db.InventoryItems.AsNoTracking() on finishedLot.InventoryItemId equals item.Id
                                where output.CompanyId == CompanyId && orderIds.Contains(output.ProductionOrderId)
                                orderby output.ProducedAtUtc
                                select new TraceabilityRow(
                                    output.FinishedLotId == lot.Id ? "بچ نهایی مورد جست‌وجو" : "محصول مرتبط در زنجیره",
                                    order.OrderNumber, finishedLot.LotCode, item.Name, output.Quantity, output.ProducedAtUtc))
                                .Take(2000).ToListAsync();

        TraceabilityRows = materialRows.Concat(outputRows).OrderBy(x => x.AtUtc).ToList();
        TraceabilityMessage = truncated
            ? $"ردیابی زنجیره چندمرحله‌ای تا سقف ایمنی {relatedOrderIds.Count:N0} دستور انجام شد؛ برای ادامه، زنجیره را از بچ مرتبط بعدی جست‌وجو کنید."
            : $"ردیابی کامل زنجیره چندمرحله‌ای برای {relatedOrderIds.Count:N0} دستور تولید مرتبط پیدا شد.";
    }

    private async Task LoadAsync()
    {
        ActiveCostingPolicy = await db.CompanyCostingPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.IsActive);
        var rateHistory = await db.ManufacturingCostRates.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.EffectiveFromUtc <= DateTime.UtcNow)
            .OrderByDescending(x => x.EffectiveFromUtc).ToListAsync();
        CostRates = rateHistory.GroupBy(x => x.RateType).Select(x => new CostRateRow(x.Key, x.First().UnitRate, x.First().CurrencyCode, x.First().EffectiveFromUtc)).OrderBy(x => x.Type).ToList();
        if (ActiveCostingPolicy is not null) { SelectedValuationMethod = ActiveCostingPolicy.ValuationMethod; SelectedReportingFramework = ActiveCostingPolicy.ReportingFramework; SelectedPickingMethod = ActiveCostingPolicy.PhysicalPickingMethod; ManagementOnly = ActiveCostingPolicy.ManagementOnly; }
        Items = await db.InventoryItems.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.Sku).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.Code).ToListAsync();
        AvailableLots = await db.InventoryLots.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.QualityStatus == InventoryLotQualityStatus.Released && (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date)).OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.LotCode).Take(500).ToListAsync();
        Boms = await (from bom in db.ManufacturingBoms.AsNoTracking()
                      join product in db.InventoryItems.AsNoTracking() on bom.ProductItemId equals product.Id
                      where bom.CompanyId == CompanyId && product.CompanyId == CompanyId
                      orderby bom.ProductItemId, bom.Version
                      select new BomRow(bom.Id, product.Sku, product.Name, bom.Version, bom.OutputQuantity, bom.Status,
                          db.ManufacturingBomLines.Count(line => line.CompanyId == CompanyId && line.BomId == bom.Id))).ToListAsync();
        var orderHeaders = await (from order in db.ProductionOrders.AsNoTracking()
                                  join product in db.InventoryItems.AsNoTracking() on order.ProductItemId equals product.Id
                                  where order.CompanyId == CompanyId
                                  orderby order.CreatedAtUtc descending
                                  select new { order.Id, Number = order.OrderNumber, ProductName = product.Name, order.PlannedQuantity, order.GoodQuantity, order.ScrapQuantity, order.Status })
                                 .Take(100).ToListAsync();
        var visibleOrderIds = orderHeaders.Select(x => x.Id).ToArray();
        var directCostRows = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && visibleOrderIds.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, x.Amount, CurrencyCode = x.CurrencyCode }).ToListAsync();
        var materialCostRows = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && visibleOrderIds.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, Amount = x.ExtendedCost, CurrencyCode = x.CurrencyCode }).ToListAsync();
        var orderCostRows = directCostRows.Concat(materialCostRows).ToList();
        var costDisplayByOrder = orderCostRows.GroupBy(x => x.ProductionOrderId).ToDictionary(
            group => group.Key,
            group => string.Join(" | ", group.GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(currency => currency.Key)
                .Select(currency => $"{currency.Sum(x => x.Amount):N2} {currency.Key}")));
        Orders = orderHeaders.Select(order => new OrderRow(order.Id, order.Number, order.ProductName,
            order.PlannedQuantity, order.GoodQuantity, order.ScrapQuantity, order.Status,
            costDisplayByOrder.GetValueOrDefault(order.Id, "—"))).ToList();
        CostEntries = await (from cost in db.ProductionCostEntries.AsNoTracking()
                             join order in db.ProductionOrders.AsNoTracking() on cost.ProductionOrderId equals order.Id
                             where cost.CompanyId == CompanyId && order.CompanyId == CompanyId
                             orderby cost.OccurredAtUtc descending
                             select new CostEntryRow(order.OrderNumber, cost.Category, cost.Amount, cost.CurrencyCode,
                                 cost.Description, cost.QuantitySnapshot, cost.UnitRateSnapshot, cost.OccurredAtUtc)).Take(150).ToListAsync();
        Issues = await (from issue in db.ProductionMaterialIssues.AsNoTracking()
                        join order in db.ProductionOrders.AsNoTracking() on issue.ProductionOrderId equals order.Id
                        join item in db.InventoryItems.AsNoTracking() on issue.ComponentItemId equals item.Id
                        join lot in db.InventoryLots.AsNoTracking() on issue.InventoryLotId equals lot.Id
                        where issue.CompanyId == CompanyId && order.CompanyId == CompanyId && item.CompanyId == CompanyId && lot.CompanyId == CompanyId
                        orderby issue.IssuedAtUtc descending
                        select new IssueRow(issue.Id, order.OrderNumber, item.Name, lot.LotCode, issue.Quantity, issue.ExtendedCost, issue.ValuationMethod, issue.IssuedAtUtc)).Take(100).ToListAsync();
        Operations = await (from op in db.ProductionOperationEntries.AsNoTracking()
                            join order in db.ProductionOrders.AsNoTracking() on op.ProductionOrderId equals order.Id
                            where op.CompanyId == CompanyId && order.CompanyId == CompanyId
                            orderby op.CompletedAtUtc descending
                            select new OperationRow(op.Id, order.OrderNumber, op.OperationName, op.InputQuantity, op.GoodQuantity, op.ScrapQuantity, op.ReworkQuantity, op.LaborMinutes, op.MachineMinutes, op.DowntimeMinutes, op.EnergyKwh)).Take(100).ToListAsync();
        Actions = await db.ManufacturingCorrectiveActions.AsNoTracking().Where(x => x.CompanyId == CompanyId).OrderBy(x => x.DueAtUtc)
            .Select(x => new ActionRow(x.Id, x.Title, x.OwnerUserId, x.DueAtUtc, x.Status, x.EffectivenessScore)).Take(100).ToListAsync();

        var completedOrders = await db.ProductionOrders.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.Status == ProductionOrderStatus.Completed).ToListAsync();
        var completedOrderIds = completedOrders.Select(x => x.Id).ToArray();
        var operationData = completedOrderIds.Length == 0 ? new List<ProductionOperationEntry>() : await db.ProductionOperationEntries.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId)).ToListAsync();
        var groupedOperations = operationData.GroupBy(x => x.ProductionOrderId).ToList();
        var firstOperationData = groupedOperations
            .SelectMany(group => group.Where(x => x.Sequence == group.Min(y => y.Sequence))).ToList();
        var finalOperationData = groupedOperations
            .SelectMany(group => group.Where(x => x.Sequence == group.Max(y => y.Sequence))).ToList();
        var firstPassInput = firstOperationData.Sum(x => x.InputQuantity);
        var firstPassGood = firstOperationData.Sum(x => x.GoodQuantity);
        var totalInput = finalOperationData.Sum(x => x.InputQuantity);
        var totalGood = finalOperationData.Sum(x => x.GoodQuantity);
        var totalScrap = finalOperationData.Sum(x => x.ScrapQuantity);
        var totalLabor = operationData.Sum(x => x.LaborMinutes);
        var totalDowntime = operationData.Sum(x => x.DowntimeMinutes);
        var totalEnergy = operationData.Sum(x => x.EnergyKwh);
        // Cost per unit is a closed-order metric: never mix open WIP costs into the numerator.
        var totalCost = (await db.ProductionCostEntries.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId)).SumAsync(x => (decimal?)x.Amount) ?? 0m)
            + (await db.ProductionMaterialIssues.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId)).SumAsync(x => (decimal?)x.ExtendedCost) ?? 0m);
        var costCurrencies = await db.ProductionCostEntries.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId)).Select(x => x.CurrencyCode)
            .Union(db.ProductionMaterialIssues.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId)).Select(x => x.CurrencyCode)).Distinct().CountAsync();
        var outputQty = await db.ProductionOutputs.AsNoTracking().Where(x => x.CompanyId == CompanyId && completedOrderIds.Contains(x.ProductionOrderId))
            .Join(db.InventoryLots.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.QualityStatus == InventoryLotQualityStatus.Released), output => output.FinishedLotId, lot => lot.Id, (output, lot) => output.Quantity)
            .SumAsync(x => (decimal?)x) ?? 0m;
        var verifiedActions = await db.ManufacturingCorrectiveActions.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.EffectivenessVerifiedAtUtc != null).ToListAsync();
        Kpis =
        [
            new("تحقق برنامه تولید", completedOrders.Count == 0 ? "—" : $"{completedOrders.Sum(x => x.GoodQuantity) / Math.Max(completedOrders.Sum(x => x.PlannedQuantity), 0.000001m) * 100m:N1}", "%", "مقدار سالم دستورهای بسته‌شده نسبت به برنامه"),
            new("بازده بار اول (FPY)", firstPassInput <= 0 ? "—" : $"{firstPassGood / firstPassInput * 100m:N1}", "%", "خروجی سالم نخستین مرحله نسبت به ورودی همان مرحله"),
            new("نرخ ضایعات مرحله نهایی", totalInput <= 0 ? "—" : $"{totalScrap / totalInput * 100m:N1}", "%", "ضایعات مرحله نهایی نسبت به ورودی همان مرحله"),
            new("توقف ماشین", $"{totalDowntime:N1}", "دقیقه", "مجموع زمان توقف ثبت‌شده در عملیات دستورهای بسته‌شده"),
            new("انرژی به ازای محصول سالم", totalGood <= 0 ? "—" : $"{totalEnergy / totalGood:N3}", "kWh/unit", "انرژی ثبت‌شده تقسیم بر محصول سالم"),
            new("بهره‌وری نیروی انسانی", totalLabor <= 0 ? "—" : $"{totalGood / (totalLabor / 60m):N2}", "unit/hour", "خروجی سالم تقسیم بر ساعت کار ثبت‌شده"),
            new("هزینه ثبت‌شده به ازای خروجی", outputQty <= 0 || costCurrencies > 1 ? "—" : $"{totalCost / outputQty:N2}", costCurrencies > 1 ? "ارزهای متفاوت" : "currency/unit", "در صورت چندارزی بودن، تا ثبت نرخ تبدیل مصوب تجمیع نمی‌شود"),
            new("اثربخشی اقدامات اصلاحی", verifiedActions.Count == 0 ? "—" : $"{verifiedActions.Count(x => x.Status == CorrectiveActionStatus.Effective) / (decimal)verifiedActions.Count * 100m:N1}", "%", "اقداماتی که در ارزیابی امتیاز ۸۰ یا بیشتر گرفته‌اند")
        ];
    }
}
