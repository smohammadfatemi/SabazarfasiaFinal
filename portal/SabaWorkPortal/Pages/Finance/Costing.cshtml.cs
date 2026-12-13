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
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed record CostRateRow(ManufacturingCostRateType Type, decimal Rate, string Currency, DateTime EffectiveFromUtc);
    public sealed record OrderCostRow(string Number, string Product, string Status, decimal Planned, decimal Good, decimal Produced, string CostByCurrency, string UnitCostByCurrency);
    public sealed record CostEntryRow(string OrderNumber, string Product, ProductionCostCategory Category, decimal Amount, string Currency, string Description, DateTime OccurredAtUtc);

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
        ManufacturingCostRateType.DirectLaborPerMinute => "دستمزد مستقیم به‌ازای دقیقه",
        ManufacturingCostRateType.MachinePerMinute => "هزینه ماشین‌آلات به‌ازای دقیقه",
        ManufacturingCostRateType.EnergyPerKwh => "هزینه انرژی به‌ازای کیلووات‌ساعت",
        ManufacturingCostRateType.DowntimePerMinute => "هزینه توقف به‌ازای دقیقه",
        ManufacturingCostRateType.OverheadPercent => "درصد سربار",
        _ => "سایر نرخ‌ها"
    };

    public string CategoryName(ProductionCostCategory category) => category switch
    {
        ProductionCostCategory.Material => "مواد مستقیم",
        ProductionCostCategory.Labor => "دستمزد مستقیم",
        ProductionCostCategory.Machine => "ماشین‌آلات و توقف",
        ProductionCostCategory.Energy => "انرژی",
        ProductionCostCategory.Quality => "کنترل کیفیت",
        ProductionCostCategory.Overhead => "سربار",
        ProductionCostCategory.Freight => "حمل",
        _ => "سایر هزینه‌ها"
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

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        TempData["FinanceCostingError"] = message;
        await LoadAsync(ct);
        return Page();
    }
}
