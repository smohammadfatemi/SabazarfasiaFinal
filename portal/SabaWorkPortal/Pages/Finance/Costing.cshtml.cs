using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class CostingModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public InventoryValuationMethod SelectedValuationMethod { get; set; } = InventoryValuationMethod.ActualLotCost;
    [BindProperty] public InventoryReportingFramework SelectedReportingFramework { get; set; } = InventoryReportingFramework.LocalGAAP;
    [BindProperty] public bool ManagementOnly { get; set; }
    [BindProperty] public ManufacturingCostRateType CostRateType { get; set; } = ManufacturingCostRateType.DirectLaborPerMinute;
    [BindProperty] public decimal CostRateValue { get; set; }
    [BindProperty] public string CostRateCurrency { get; set; } = "IRR";
    [BindProperty] public string CostRateEffectiveFrom { get; set; } = PersianDateFormatter.Today;
    [BindProperty] public long OrderId { get; set; }
    [BindProperty] public ProductionCostCategory CostCategory { get; set; }
    [BindProperty] public decimal CostAmount { get; set; }
    [BindProperty] public string CostCurrency { get; set; } = "IRR";
    [BindProperty] public string CostDescription { get; set; } = "";

    public CompanyCostingPolicy? ActivePolicy { get; private set; }
    public bool CanManage { get; private set; }
    public IReadOnlyList<CostRateRow> Rates { get; private set; } = [];
    public IReadOnlyList<SelectListItem> OrderOptions { get; private set; } = [];
    public IReadOnlyList<OrderCostRow> Orders { get; private set; } = [];
    public IReadOnlyList<CostEntryRow> Entries { get; private set; } = [];
    public IReadOnlyList<LotCostRow> LotAllocations { get; private set; } = [];
    public IReadOnlyList<WipCostRow> WorkInProcess { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed record CostRateRow(ManufacturingCostRateType Type, decimal Rate, string Currency, DateTime EffectiveFromUtc);
    public sealed record OrderCostRow(string Number, string Product, string Status, decimal Planned, decimal Good, decimal Produced, string CostByCurrency, string UnitCostByCurrency);
    public sealed record CostEntryRow(string OrderNumber, string Product, ProductionCostCategory Category, decimal Amount, string Currency, string Description, DateTime OccurredAtUtc);
    public sealed record LotCostRow(string OrderNumber, string Product, string LotCode, ProductionCostCategory Category, string SourceType, long SourceId, decimal Amount, decimal Quantity, decimal UnitCost, string Currency, string Description);
    public sealed record WipCostRow(string OrderNumber, string Currency, decimal Amount);
    private sealed record CostSourceSnapshot(string SourceType, long SourceId, ProductionCostCategory Category, string Currency, decimal Amount, string Description);
    private sealed record OutputLotSnapshot(long LotId, string LotCode, decimal Quantity, bool IsReleased);

    private int CompanyId => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> RoleAsync(CancellationToken ct)
        => CompanyId <= 0 || UserId.Length == 0 ? null
            : await db.CompanyMemberships.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
                .Select(x => x.Role).FirstOrDefaultAsync(ct);

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await RoleAsync(ct);
        return role is "CompanyAdmin" or "FinanceManager" or "CostAccountant";
    }

    public string RateName(ManufacturingCostRateType type) => type switch
{
    ManufacturingCostRateType.DirectLaborPerMinute => "\u062f\u0633\u062a\u0645\u0632\u062f\u0020\u0645\u0633\u062a\u0642\u06cc\u0645\u0020\u0628\u0647\u200c\u0627\u0632\u0627\u06cc\u0020\u062f\u0642\u06cc\u0642\u0647",
    ManufacturingCostRateType.MachinePerMinute => "\u0647\u0632\u06cc\u0646\u0647\u0020\u0645\u0627\u0634\u06cc\u0646\u200c\u0622\u0644\u0627\u062a\u0020\u0628\u0647\u200c\u0627\u0632\u0627\u06cc\u0020\u062f\u0642\u06cc\u0642\u0647",
    ManufacturingCostRateType.EnergyPerKwh => "\u0647\u0632\u06cc\u0646\u0647\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0628\u0647\u200c\u0627\u0632\u0627\u06cc\u0020\u06a9\u06cc\u0644\u0648\u0648\u0627\u062a\u200c\u0633\u0627\u0639\u062a",
    ManufacturingCostRateType.DowntimePerMinute => "\u0647\u0632\u06cc\u0646\u0647\u0020\u062a\u0648\u0642\u0641\u0020\u0628\u0647\u200c\u0627\u0632\u0627\u06cc\u0020\u062f\u0642\u06cc\u0642\u0647",
    ManufacturingCostRateType.OverheadPercent => "\u062f\u0631\u0635\u062f\u0020\u0633\u0631\u0628\u0627\u0631",
    _ => "\u0633\u0627\u06cc\u0631\u0020\u0646\u0631\u062e\u200c\u0647\u0627"
};

public string CategoryName(ProductionCostCategory category) => category switch
{
    ProductionCostCategory.Material => "\u0645\u0648\u0627\u062f\u0020\u0645\u0633\u062a\u0642\u06cc\u0645",
    ProductionCostCategory.Labor => "\u062f\u0633\u062a\u0645\u0632\u062f\u0020\u0645\u0633\u062a\u0642\u06cc\u0645",
    ProductionCostCategory.Machine => "\u0645\u0627\u0634\u06cc\u0646\u200c\u0622\u0644\u0627\u062a\u0020\u0648\u0020\u062a\u0648\u0642\u0641",
    ProductionCostCategory.Energy => "\u0627\u0646\u0631\u0698\u06cc",
    ProductionCostCategory.Quality => "\u06a9\u0646\u062a\u0631\u0644\u0020\u06a9\u06cc\u0641\u06cc\u062a",
    ProductionCostCategory.Overhead => "\u0633\u0631\u0628\u0627\u0631",
    ProductionCostCategory.Freight => "\u062d\u0645\u0644",
    _ => "\u0633\u0627\u06cc\u0631\u0020\u0647\u0632\u06cc\u0646\u0647\u200c\u0647\u0627"
};

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = CompanyId;
        CanManage = await CanManageAsync(ct);
        var now = DateTime.UtcNow;
        ActivePolicy = await db.CompanyCostingPolicies.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.IsActive, ct);

        if (ActivePolicy is not null)
        {
            SelectedValuationMethod = ActivePolicy.ValuationMethod;
            SelectedReportingFramework = ActivePolicy.ReportingFramework;
            ManagementOnly = ActivePolicy.ManagementOnly;
        }

        var rateHistory = await db.ManufacturingCostRates.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EffectiveFromUtc <= now)
            .OrderByDescending(x => x.EffectiveFromUtc)
            .ToListAsync(ct);
        Rates = rateHistory.GroupBy(x => x.RateType)
            .Select(x => new CostRateRow(x.Key, x.First().UnitRate, x.First().CurrencyCode, x.First().EffectiveFromUtc))
            .OrderBy(x => x.Type).ToArray();

        var orderHeaders = await (
            from order in db.ProductionOrders.AsNoTracking()
            join item in db.InventoryItems.AsNoTracking()
                on new { order.CompanyId, ItemId = order.ProductItemId }
                equals new { item.CompanyId, ItemId = item.Id }
            where order.CompanyId == companyId
            orderby order.CreatedAtUtc descending
            select new { order.Id, order.OrderNumber, Product = item.Name, order.Status, order.PlannedQuantity, order.GoodQuantity })
            .Take(100).ToListAsync(ct);

        OrderOptions = orderHeaders
            .Where(x => x.Status is not ProductionOrderStatus.Cancelled)
            .Select(x => new SelectListItem(x.OrderNumber + " - " + x.Product, x.Id.ToString()))
            .ToArray();

        var ids = orderHeaders.Select(x => x.Id).ToArray();
        if (ids.Length == 0)
        {
            Orders = [];
            Entries = [];
            LotAllocations = [];
            WorkInProcess = [];
            return;
        }

        var material = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == companyId && ids.Contains(x.ProductionOrderId))
            .GroupBy(x => new { x.ProductionOrderId, x.CurrencyCode })
            .Select(g => new { g.Key.ProductionOrderId, g.Key.CurrencyCode, Amount = g.Sum(x => x.ExtendedCost) })
            .ToListAsync(ct);

        var direct = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && ids.Contains(x.ProductionOrderId))
            .GroupBy(x => new { x.ProductionOrderId, x.CurrencyCode })
            .Select(g => new { g.Key.ProductionOrderId, g.Key.CurrencyCode, Amount = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        var outputs = await db.ProductionOutputs.AsNoTracking()
            .Where(x => x.CompanyId == companyId && ids.Contains(x.ProductionOrderId))
            .GroupBy(x => x.ProductionOrderId)
            .Select(g => new { OrderId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.OrderId, x => x.Quantity, ct);

        var costs = material.Concat(direct)
            .GroupBy(x => new { x.ProductionOrderId, Currency = x.CurrencyCode })
            .ToDictionary(g => (g.Key.ProductionOrderId, g.Key.Currency),
                g => g.Sum(x => x.Amount));

        var materialSources = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == companyId && ids.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, x.Id, x.CurrencyCode, x.ExtendedCost, x.ComponentItemId })
            .ToListAsync(ct);
        var directSources = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && ids.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, x.Id, x.CurrencyCode, x.Amount, x.Category, x.Description })
            .ToListAsync(ct);
        var outputLots = await (
            from output in db.ProductionOutputs.AsNoTracking()
            join lot in db.InventoryLots.AsNoTracking()
                on new { output.CompanyId, LotId = output.FinishedLotId }
                equals new { lot.CompanyId, LotId = lot.Id }
            where output.CompanyId == companyId && ids.Contains(output.ProductionOrderId)
            select new { output.ProductionOrderId, LotId = lot.Id, lot.LotCode,
                output.Quantity, lot.QualityStatus })
            .ToListAsync(ct);

        var lotRows = new List<LotCostRow>();
        var wipRows = new List<WipCostRow>();
        foreach (var order in orderHeaders)
        {
            var sourceSnapshots = materialSources
                .Where(x => x.ProductionOrderId == order.Id)
                .Select(x => new CostSourceSnapshot("MaterialIssue", x.Id,
                    ProductionCostCategory.Material, x.CurrencyCode, x.ExtendedCost,
                    $"Ã˜Â­Ã™Ë†Ã˜Â§Ã™â€žÃ™â€¡ Ã™â€¦Ã™Ë†Ã˜Â§Ã˜Â¯ #{x.Id} / Ã™â€šÃ™â€žÃ™â€¦ {x.ComponentItemId}"))
                .Concat(directSources.Where(x => x.ProductionOrderId == order.Id)
                    .Select(x => new CostSourceSnapshot("ProductionCostEntry", x.Id,
                        x.Category, x.CurrencyCode, x.Amount, x.Description)))
                .ToArray();
            var orderLots = outputLots.Where(x => x.ProductionOrderId == order.Id)
                .GroupBy(x => new { x.LotId, x.LotCode, x.QualityStatus })
                .Select(g => new OutputLotSnapshot(g.Key.LotId, g.Key.LotCode, g.Sum(x => x.Quantity),
                    g.Key.QualityStatus == InventoryLotQualityStatus.Released))
                .ToArray();
            if (sourceSnapshots.Length == 0) continue;

            var allocation = ProductionLotCostAllocator.Allocate(
                sourceSnapshots.Select(x => new ProductionCostSource(x.SourceType, x.SourceId,
                    x.Category, x.Currency, x.Amount, x.Description)).ToArray(),
                orderLots.Select(x => new ProductionCostOutputTarget(x.LotId, x.Quantity, x.IsReleased)).ToArray());

            var sourceMap = sourceSnapshots.ToDictionary(x => (x.SourceType, x.SourceId));
            var lotMap = orderLots.ToDictionary(x => x.LotId);
            foreach (var row in allocation.Allocations)
            {
                var source = sourceMap[(row.SourceType, row.SourceId)];
                var lot = lotMap[row.FinishedLotId];
                lotRows.Add(new LotCostRow(order.OrderNumber, order.Product, lot.LotCode,
                    row.Category, row.SourceType, row.SourceId, row.AllocatedAmount,
                    row.OutputQuantity, row.UnitCost, row.CurrencyCode, source.Description));
            }
            foreach (var (currency, amount) in allocation.WorkInProcessCostByCurrency.Where(x => x.Value != 0m))
                wipRows.Add(new WipCostRow(order.OrderNumber, currency, amount));
        }
        LotAllocations = lotRows.OrderBy(x => x.OrderNumber).ThenBy(x => x.LotCode)
            .ThenBy(x => x.SourceType).ThenBy(x => x.SourceId).ToArray();
        WorkInProcess = wipRows.OrderBy(x => x.OrderNumber).ThenBy(x => x.Currency).ToArray();


        Orders = orderHeaders.Select(order =>
        {
            var orderCosts = costs.Where(x => x.Key.ProductionOrderId == order.Id)
                .OrderBy(x => x.Key.Currency, StringComparer.OrdinalIgnoreCase).ToArray();
            var produced = outputs.GetValueOrDefault(order.Id);
            var costDisplay = orderCosts.Length == 0 ? "—"
                : string.Join(" · ", orderCosts.Select(x => x.Key.Currency + " " + x.Value.ToString("N0")));
            var unitDisplay = orderCosts.Length == 0 || produced <= 0m ? "—"
                : string.Join(" · ", orderCosts.Select(x => x.Key.Currency + " " + (x.Value / produced).ToString("N2")));
            var status = order.Status switch
            {
                ProductionOrderStatus.Planned => "برنامه‌ریزی‌شده",
                ProductionOrderStatus.Released => "آزادشده",
                ProductionOrderStatus.InProgress => "در حال تولید",
                ProductionOrderStatus.QualityHold => "توقف کنترل کیفیت",
                ProductionOrderStatus.Completed => "تکمیل‌شده",
                _ => "لغوشده"
            };
            return new OrderCostRow(order.OrderNumber, order.Product, status, order.PlannedQuantity,
                order.GoodQuantity, produced, costDisplay, unitDisplay);
        }).ToArray();

        Entries = await (
            from cost in db.ProductionCostEntries.AsNoTracking()
            join order in db.ProductionOrders.AsNoTracking()
                on new { cost.CompanyId, cost.ProductionOrderId }
                equals new { order.CompanyId, ProductionOrderId = order.Id }
            join item in db.InventoryItems.AsNoTracking()
                on new { order.CompanyId, ItemId = order.ProductItemId }
                equals new { item.CompanyId, ItemId = item.Id }
            where cost.CompanyId == companyId
            orderby cost.OccurredAtUtc descending
            select new CostEntryRow(order.OrderNumber, item.Name, cost.Category, cost.Amount,
                cost.CurrencyCode, cost.Description, cost.OccurredAtUtc))
            .Take(150).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinanceCostingNotice"] as string;
        Error = TempData["FinanceCostingError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSavePolicyAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        if (!Enum.IsDefined(SelectedValuationMethod) || !Enum.IsDefined(SelectedReportingFramework))
            return await InvalidAsync("روش ارزش‌گذاری یا چارچوب گزارشگری معتبر نیست.", ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var active = await db.CompanyCostingPolicies
            .Where(x => x.CompanyId == CompanyId && x.IsActive).ToListAsync(ct);
        var pickingMethod = active.FirstOrDefault()?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual;
        foreach (var policy in active) policy.IsActive = false;
        var policyVersion = new CompanyCostingPolicy
        {
            CompanyId = CompanyId,
            ValuationMethod = SelectedValuationMethod,
            ReportingFramework = SelectedReportingFramework,
            PhysicalPickingMethod = pickingMethod,
            ManagementOnly = ManagementOnly,
            IsActive = true,
            EffectiveFromUtc = DateTime.UtcNow,
            ApprovedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.CompanyCostingPolicies.Add(policyVersion);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(CompanyCostingPolicy),
            EntityId = policyVersion.Id.ToString(), ActionKey = "PolicyVersionCreated",
            NewValue = $"Valuation={SelectedValuationMethod};Framework={SelectedReportingFramework};ManagementOnly={ManagementOnly}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceCostingNotice"] = "سیاست حسابداری بهای تمام‌شده ثبت و نسخه قبلی بایگانی شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveRateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        CostRateCurrency = (CostRateCurrency ?? "").Trim().ToUpperInvariant();
        if (!Enum.IsDefined(CostRateType) || CostRateValue < 0
            || (CostRateType != ManufacturingCostRateType.OverheadPercent && CostRateValue == 0)
            || CostRateValue > 999999999999m || CostRateCurrency.Length != 3
            || !CostRateCurrency.All(char.IsAsciiLetter)
            || !PersianDateParser.TryParseDate(CostRateEffectiveFrom, out var effectiveDate)
            || (CostRateType == ManufacturingCostRateType.OverheadPercent && CostRateValue > 1000m))
            return await InvalidAsync("نوع نرخ، مبلغ، ارز یا تاریخ اثرگذاری معتبر نیست.", ct);

        var effectiveFrom = DateTime.SpecifyKind(effectiveDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        if (await db.ManufacturingCostRates.AnyAsync(x => x.CompanyId == CompanyId
            && x.RateType == CostRateType && x.EffectiveFromUtc == effectiveFrom, ct))
            return await InvalidAsync("برای این نوع نرخ در تاریخ انتخاب‌شده قبلاً رکورد ثبت شده است.", ct);

                await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rate = new ManufacturingCostRate
        {
            CompanyId = CompanyId,
            RateType = CostRateType,
            UnitRate = CostRateValue,
            CurrencyCode = CostRateCurrency,
            EffectiveFromUtc = effectiveFrom,
            CreatedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.ManufacturingCostRates.Add(rate);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(ManufacturingCostRate),
            EntityId = rate.Id.ToString(), ActionKey = "CostRateCreated",
            NewValue = $"Type={CostRateType};Rate={CostRateValue};Currency={CostRateCurrency};EffectiveFrom={effectiveFrom:O}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceCostingNotice"] = "نرخ هزینه با تاریخ اثرگذاری ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCostAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        CostCurrency = (CostCurrency ?? "").Trim().ToUpperInvariant();
        if (OrderId <= 0 || !Enum.IsDefined(CostCategory) || CostAmount <= 0m
            || CostAmount > 999999999999999m || CostCurrency.Length != 3
            || !CostCurrency.All(char.IsAsciiLetter) || string.IsNullOrWhiteSpace(CostDescription)
            || CostDescription.Trim().Length > 300)
            return await InvalidAsync("اطلاعات هزینه مستقیم معتبر نیست.", ct);

        var order = await db.ProductionOrders.SingleOrDefaultAsync(
            x => x.CompanyId == CompanyId && x.Id == OrderId && x.Status != ProductionOrderStatus.Cancelled, ct);
        if (order is null) return await InvalidAsync("سفارش تولید انتخاب‌شده در شرکت فعال وجود ندارد یا لغو شده است.", ct);

                await using var tx = await db.Database.BeginTransactionAsync(ct);
        var entry = new ProductionCostEntry
        {
            CompanyId = CompanyId,
            ProductionOrderId = order.Id,
            Category = CostCategory,
            Amount = decimal.Round(CostAmount, 2, MidpointRounding.AwayFromZero),
            CurrencyCode = CostCurrency,
            Description = CostDescription.Trim(),
            RecordedByUserId = UserId,
            OccurredAtUtc = DateTime.UtcNow
        };
        db.ProductionCostEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(ProductionCostEntry),
            EntityId = entry.Id.ToString(), ActionKey = "ProductionCostRecorded",
            NewValue = $"Order={order.OrderNumber};Category={CostCategory};Amount={entry.Amount};Currency={entry.CurrencyCode}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceCostingNotice"] = "هزینه به پرونده مالی سفارش تولید متصل شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCalculateOperationCostsAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var companyId = CompanyId;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var operations = await db.ProductionOperationEntries
            .Where(x => x.CompanyId == companyId && x.CompletedAtUtc != null)
            .OrderBy(x => x.StartedAtUtc)
            .ToListAsync(ct);
        var existingOperationIds = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SourceOperationEntryId != null)
            .Select(x => x.SourceOperationEntryId!.Value)
            .ToHashSetAsync(ct);
        var rateHistory = await db.ManufacturingCostRates.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.EffectiveFromUtc)
            .ToListAsync(ct);

        var created = 0;
        var skipped = 0;
        foreach (var operation in operations)
        {
            if (existingOperationIds.Contains(operation.Id))
            {
                skipped++;
                continue;
            }

            var effectiveRates = ManufacturingCostCalculator.SelectEffectiveRates(
                rateHistory, operation.StartedAtUtc);
            var calculated = ManufacturingCostCalculator.Calculate(
                new ManufacturingOperationCostInput(
                    operation.LaborMinutes,
                    operation.MachineMinutes,
                    operation.DowntimeMinutes,
                    operation.EnergyKwh),
                effectiveRates,
                operation.OperationCode,
                operation.OperationName);

            foreach (var line in calculated)
            {
                db.ProductionCostEntries.Add(new ProductionCostEntry
                {
                    CompanyId = companyId,
                    ProductionOrderId = operation.ProductionOrderId,
                    Category = line.Category,
                    Amount = line.Amount,
                    QuantitySnapshot = line.Quantity,
                    UnitRateSnapshot = line.UnitRate,
                    CostRateId = line.CostRateId,
                    SourceOperationEntryId = operation.Id,
                    CurrencyCode = line.CurrencyCode,
                    Description = line.Description.Length <= 300
                        ? line.Description : line.Description[..300],
                    RecordedByUserId = UserId,
                    OccurredAtUtc = operation.StartedAtUtc
                });
                created++;
            }
            existingOperationIds.Add(operation.Id);
        }

        if (created > 0)
        {
            await db.SaveChangesAsync(ct);
            db.FinanceAuditEvents.Add(new FinanceAuditEvent
            {
                CompanyId = companyId,
                EntityType = nameof(ProductionCostEntry),
                EntityId = "operation-costs",
                ActionKey = "ProductionOperationCostsCalculated",
                NewValue = $"Created={created};SkippedOperations={skipped}",
                UserId = UserId,
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);

        TempData["FinanceCostingNotice"] = $"\u0645\u062d\u0627\u0633\u0628\u0647 \u0647\u0632\u06cc\u0646\u0647 \u0639\u0645\u0644\u06cc\u0627\u062a \u0627\u0646\u062c\u0627\u0645 \u0634\u062f: {created} \u0631\u062f\u06cc\u0641 \u0647\u0632\u06cc\u0646\u0647 \u062b\u0628\u062a \u0648 {skipped} \u0639\u0645\u0644\u06cc\u0627\u062a \u0642\u0628\u0644\u0627\u064b \u0645\u062d\u0627\u0633\u0628\u0647\u200c\u0634\u062f\u0647 \u0631\u062f \u0634\u062f.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostSaveSnapshotAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        await LoadAsync(ct);
        var companyId = CompanyId;
        var orders = await db.ProductionOrders.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status != ProductionOrderStatus.Cancelled)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.Id, x.OrderNumber }).ToListAsync(ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var savedCount = 0;
        foreach (var order in orders)
        {
            var material = await db.ProductionMaterialIssues.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.ProductionOrderId == order.Id)
                .GroupBy(x => x.CurrencyCode)
                .Select(g => new { Currency = g.Key, Amount = g.Sum(x => x.ExtendedCost) }).ToListAsync(ct);
            var direct = await db.ProductionCostEntries.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.ProductionOrderId == order.Id)
                .GroupBy(x => x.CurrencyCode)
                .Select(g => new { Currency = g.Key, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
            var currencies = material.Select(x => x.Currency).Union(direct.Select(x => x.Currency))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

            foreach (var currency in currencies)
            {
                var total = material.Where(x => x.Currency == currency).Sum(x => x.Amount)
                    + direct.Where(x => x.Currency == currency).Sum(x => x.Amount);
                if (total <= 0m) continue;

                var materialSourcesForCurrency = await db.ProductionMaterialIssues.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.ProductionOrderId == order.Id && x.CurrencyCode == currency)
                    .Select(x => new { x.Id, Amount = x.ExtendedCost }).ToListAsync(ct);
                var costSourcesForCurrency = await db.ProductionCostEntries.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.ProductionOrderId == order.Id && x.CurrencyCode == currency)
                    .Select(x => new { x.Id, x.Amount, x.Category }).ToListAsync(ct);
                var sourceTotals = materialSourcesForCurrency
                    .Select(x => (Type: "MaterialIssue", Id: x.Id, Category: ProductionCostCategory.Material, Amount: x.Amount))
                    .Concat(costSourcesForCurrency.Select(x => (Type: "ProductionCostEntry", Id: x.Id, Category: x.Category, Amount: x.Amount)))
                    .ToDictionary(x => (x.Type, x.Id), x => x);                var lotLines = LotAllocations.Where(x => x.OrderNumber == order.OrderNumber
                    && x.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase)).ToArray();
                var allocated = lotLines.Sum(x => x.Amount);
                var wip = decimal.Round(total - allocated, 2, MidpointRounding.AwayFromZero);
                if (wip < 0m) throw new InvalidOperationException("ØªØ®ØµÛŒØµ Ø¨Ù‡Ø§ÛŒ ØªÙ…Ø§Ù…â€ŒØ´Ø¯Ù‡ Ø§Ø² Ù…Ø¨Ù„Øº Ù…Ù†Ø§Ø¨Ø¹ Ø¨ÛŒØ´ØªØ± Ø´Ø¯Ù‡ Ø§Ø³Øª.");

                var version = (await db.ProductionCostingSnapshots
                    .Where(x => x.CompanyId == companyId && x.ProductionOrderId == order.Id)
                    .Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
                var snapshot = new ProductionCostingSnapshot
                {
                    CompanyId = companyId,
                    ProductionOrderId = order.Id,
                    Version = version,
                    Status = ProductionCostingSnapshotStatus.Calculated,
                    ValuationMethod = ActivePolicy?.ValuationMethod ?? InventoryValuationMethod.ActualLotCost,
                    CurrencyCode = currency,
                    TotalCost = total,
                    AllocatedCost = allocated,
                    WorkInProcessCost = wip,
                    CalculatedByUserId = UserId,
                    CalculatedAtUtc = DateTime.UtcNow
                };
                foreach (var lot in lotLines)
                {
                    snapshot.Lines.Add(new ProductionCostingSnapshotLine
                    {
                        CompanyId = companyId,
                        ProductionOrderId = order.Id,
                        SourceType = lot.SourceType,
                        SourceId = lot.SourceId,
                        Category = lot.Category,
                        CurrencyCode = currency,
                        SourceAmount = lot.Amount,
                        AllocatedAmount = lot.Amount,
                        FinishedLotId = db.ProductionOutputs.Where(x => x.CompanyId == companyId
                            && x.ProductionOrderId == order.Id)
                            .Join(db.InventoryLots, output => new { output.CompanyId, LotId = output.FinishedLotId },
                                lotEntity => new { lotEntity.CompanyId, LotId = lotEntity.Id },
                                (output, lotEntity) => new { output, lotEntity })
                            .Where(x => x.lotEntity.LotCode == lot.LotCode)
                            .Select(x => (long?)x.lotEntity.Id).FirstOrDefault(),
                        OutputQuantity = lot.Quantity,
                        UnitCost = lot.UnitCost,
                        Description = lot.Description,
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
                var allocatedBySource = lotLines.GroupBy(x => (x.SourceType, x.SourceId))
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
                foreach (var source in sourceTotals.Values)
                {
                    var remaining = decimal.Round(source.Amount - allocatedBySource.GetValueOrDefault((source.Type, source.Id)),
                        2, MidpointRounding.AwayFromZero);
                    if (remaining <= 0m) continue;
                    snapshot.Lines.Add(new ProductionCostingSnapshotLine
                    {
                        CompanyId = companyId,
                        ProductionOrderId = order.Id,
                        SourceType = source.Type,
                        SourceId = source.Id,
                        Category = source.Category,
                        CurrencyCode = currency,
                        SourceAmount = remaining,
                        WorkInProcessAmount = remaining,
                        Description = "Ù…Ø§Ù†Ø¯Ù‡ Ù‡Ù…ÛŒÙ† Ù…Ù†Ø¨Ø¹ Ø¯Ø± Ø¬Ø±ÛŒØ§Ù† Ø³Ø§Ø®Øª",
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
                db.ProductionCostingSnapshots.Add(snapshot);
                savedCount++;
            }
        }
        if (savedCount == 0)
        {
            await tx.RollbackAsync(ct);
            TempData["FinanceCostingError"] = "Ø¨Ø±Ø§ÛŒ Ø³ÙØ§Ø±Ø´â€ŒÙ‡Ø§ÛŒ Ø§Ù†ØªØ®Ø§Ø¨â€ŒØ´Ø¯Ù‡ Ù‡Ø²ÛŒÙ†Ù‡ Ù‚Ø§Ø¨Ù„ Ø°Ø®ÛŒØ±Ù‡â€ŒØ§ÛŒ ÙˆØ¬ÙˆØ¯ Ù†Ø¯Ø§Ø±Ø¯.";
            return RedirectToPage();
        }

        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = nameof(ProductionCostingSnapshot),
            EntityId = string.Join(",", db.ChangeTracker.Entries<ProductionCostingSnapshot>()
                .Where(x => x.State == EntityState.Unchanged).Select(x => x.Entity.Id)),
            ActionKey = "ProductionCostingSnapshotsCreated",
            NewValue = $"Snapshots={savedCount}",
            UserId = UserId,
            OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceCostingNotice"] = $"Ù†Ø³Ø®Ù‡ Ù…Ø­Ø§Ø³Ø¨Ø§Øª Ø¨Ù‡Ø§ÛŒ ØªÙ…Ø§Ù…â€ŒØ´Ø¯Ù‡ Ø¨Ø±Ø§ÛŒ {savedCount} Ø³ÙØ§Ø±Ø´/Ø§Ø±Ø² Ø°Ø®ÛŒØ±Ù‡ Ø´Ø¯Ø› Ù‡ÛŒÚ† Ø³Ù†Ø¯ Ø­Ø³Ø§Ø¨Ø¯Ø§Ø±ÛŒ Ø«Ø¨Øª Ù†Ø´Ø¯Ù‡ Ø§Ø³Øª.";
        return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        TempData["FinanceCostingError"] = message;
        await LoadAsync(ct);
        return Page();
    }
}
