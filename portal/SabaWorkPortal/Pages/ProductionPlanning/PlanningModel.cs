using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ProductionPlanning;

[Authorize]
public sealed class PlanningModel(PortalDbContext db) : PageModel
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private static readonly string[] PlannerRoles = ["CompanyAdmin", "ProductionManager", "ProductionPlanner"];

    public string Stage { get; private set; } = "demand";
    public bool CanManage { get; private set; }
    public IReadOnlyList<InventoryItem> Products { get; private set; } = [];
    public IReadOnlyList<ProductionDemand> Demands { get; private set; } = [];
    public IReadOnlyList<ProductionPlanningRun> Runs { get; private set; } = [];
    public IReadOnlyList<ProductionMaterialRequirement> Materials { get; private set; } = [];
    public IReadOnlyList<ProductionWorkCenter> WorkCenters { get; private set; } = [];
    public IReadOnlyList<MaintenanceAsset> AvailableMaintenanceAssets { get; private set; } = [];
    public IReadOnlyList<ProductionRoutingOperation> Routings { get; private set; } = [];
    public IReadOnlyList<ProductionCapacityLoad> CapacityLoads { get; private set; } = [];
    public IReadOnlyList<ProductionPlanningCalendarDay> CalendarDays { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public int ProductItemId { get; set; }
    [BindProperty] public decimal DemandQuantity { get; set; }
    [BindProperty] public string DemandDueDate { get; set; } = PersianDateFormatter.Today;
    [BindProperty] public int DemandPriority { get; set; } = 3;
    [BindProperty] public ProductionDemandSource DemandSource { get; set; } = ProductionDemandSource.Manual;
    [BindProperty] public string? SourceReference { get; set; }
    [BindProperty] public long PlanningRunId { get; set; }
    [BindProperty] public string HorizonStart { get; set; } = PersianDateFormatter.Today;
    [BindProperty] public string HorizonEnd { get; set; } = PersianDateFormatter.Format(DateTime.Today.AddDays(30));
    [BindProperty] public string WorkCenterCode { get; set; } = "";
    [BindProperty] public string WorkCenterName { get; set; } = "";
    [BindProperty] public int? WorkCenterMaintenanceAssetId { get; set; }
    [BindProperty] public decimal MinutesPerShift { get; set; } = 480m;
    [BindProperty] public int ShiftsPerDay { get; set; } = 1;
    [BindProperty] public int WorkingDaysPerWeek { get; set; } = 6;
    [BindProperty] public int RoutingProductItemId { get; set; }
    [BindProperty] public int RoutingWorkCenterId { get; set; }
    [BindProperty] public string OperationCode { get; set; } = "";
    [BindProperty] public string OperationName { get; set; } = "";
    [BindProperty] public int OperationSequence { get; set; } = 1;
    [BindProperty] public decimal SetupMinutes { get; set; }
    [BindProperty] public decimal RunMinutesPerUnit { get; set; }
    [BindProperty] public string CalendarDate { get; set; } = PersianDateFormatter.Today;
    [BindProperty] public bool CalendarIsWorkingDay { get; set; } = true;
    [BindProperty] public decimal CalendarAvailableMinutes { get; set; } = 480m;
    [BindProperty] public string? CalendarShiftPattern { get; set; }

    public sealed record ProductionActualVarianceRow(string OrderNumber, string ProductName,
        decimal PlannedQuantity, decimal GoodQuantity, decimal ScrapQuantity, decimal ReworkQuantity,
        decimal? PlannedMachineMinutes, decimal ActualMachineMinutes, string ActualCostDisplay,
        ProductionOrderStatus Status);
    public sealed record MaterialActualVarianceRow(string OrderNumber, string ComponentName,
        decimal PlannedQuantity, decimal IssuedQuantity, decimal VarianceQuantity);

    public IReadOnlyList<ProductionActualVarianceRow> ProductionActuals { get; private set; } = [];
    public IReadOnlyList<MaterialActualVarianceRow> MaterialActuals { get; private set; } = [];

    private async Task LoadActualVarianceAsync()
    {
        var orders = await (from order in db.ProductionOrders.AsNoTracking()
                            join product in db.InventoryItems.AsNoTracking() on order.ProductItemId equals product.Id
                            where order.CompanyId == CompanyId && product.CompanyId == CompanyId && order.PlanningLineId != null
                            orderby order.CreatedAtUtc descending
                            select new
                            {
                                order.Id, order.PlanningLineId, order.OrderNumber, ProductName = product.Name,
                                order.PlannedQuantity, order.GoodQuantity, order.ScrapQuantity,
                                order.ReworkQuantity, order.Status
                            }).Take(100).ToListAsync();
        if (orders.Count == 0) return;

        var orderIds = orders.Select(x => x.Id).ToList();
        var lineIds = orders.Select(x => x.PlanningLineId!.Value).Distinct().ToList();

        var capacity = await db.ProductionCapacityLoads.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && lineIds.Contains(x.PlanningLineId))
            .GroupBy(x => x.PlanningLineId)
            .Select(g => new { LineId = g.Key, Minutes = g.Sum(x => x.RequiredMinutes) })
            .ToDictionaryAsync(x => x.LineId, x => x.Minutes);

        var operationActuals = await db.ProductionOperationEntries.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && orderIds.Contains(x.ProductionOrderId))
            .GroupBy(x => x.ProductionOrderId)
            .Select(g => new { OrderId = g.Key, Minutes = g.Sum(x => x.MachineMinutes) })
            .ToDictionaryAsync(x => x.OrderId, x => x.Minutes);

        var issues = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && orderIds.Contains(x.ProductionOrderId))
            .GroupBy(x => new { x.ProductionOrderId, x.ComponentItemId })
            .Select(g => new
            {
                g.Key.ProductionOrderId, g.Key.ComponentItemId,
                Quantity = g.Sum(x => x.Quantity)
            }).ToListAsync();
        var issueQuantities = issues.ToDictionary(x => (x.ProductionOrderId, x.ComponentItemId), x => x.Quantity);

        var plannedMaterials = await (from requirement in db.ProductionMaterialRequirements.AsNoTracking()
                                      join order in db.ProductionOrders.AsNoTracking()
                                          on requirement.PlanningLineId equals order.PlanningLineId
                                      join item in db.InventoryItems.AsNoTracking()
                                          on requirement.ComponentItemId equals item.Id
                                      where order.CompanyId == CompanyId && requirement.CompanyId == CompanyId && item.CompanyId == CompanyId && orderIds.Contains(order.Id)
                                      group new { requirement, item, order } by new
                                      {
                                          order.Id, order.OrderNumber, requirement.ComponentItemId, item.Name
                                      } into g
                                      select new
                                      {
                                          g.Key.Id, g.Key.OrderNumber, g.Key.ComponentItemId, ComponentName = g.Key.Name,
                                          Planned = g.Sum(x => x.requirement.GrossRequirement)
                                      }).ToListAsync();

        MaterialActuals = plannedMaterials.Select(x =>
        {
            var issued = issueQuantities.GetValueOrDefault((x.Id, x.ComponentItemId));
            return new MaterialActualVarianceRow(x.OrderNumber, x.ComponentName, x.Planned, issued, issued - x.Planned);
        }).OrderBy(x => x.OrderNumber).ThenBy(x => x.ComponentName).ToList();

        var issueCosts = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && orderIds.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, x.CurrencyCode, Amount = x.ExtendedCost }).ToListAsync();
        var otherCosts = await db.ProductionCostEntries.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && orderIds.Contains(x.ProductionOrderId))
            .Select(x => new { x.ProductionOrderId, x.CurrencyCode, x.Amount }).ToListAsync();
        var costDisplay = new Dictionary<long, string>();
        foreach (var order in orders)
        {
            var currencies = issueCosts.Where(x => x.ProductionOrderId == order.Id)
                .Select(x => new { x.CurrencyCode, x.Amount })
                .Concat(otherCosts.Where(x => x.ProductionOrderId == order.Id)
                    .Select(x => new { x.CurrencyCode, x.Amount }))
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key)
                .Select(g => $"{g.Sum(x => x.Amount):N2} {g.Key}")
                .ToList();
            costDisplay[order.Id] = currencies.Count == 0 ? "-" : string.Join(" | ", currencies);
        }

        ProductionActuals = orders.Select(order => new ProductionActualVarianceRow(
            order.OrderNumber, order.ProductName, order.PlannedQuantity, order.GoodQuantity,
            order.ScrapQuantity, order.ReworkQuantity,
            capacity.TryGetValue(order.PlanningLineId!.Value, out var plannedMinutes) ? plannedMinutes : null,
            operationActuals.GetValueOrDefault(order.Id), costDisplay[order.Id], order.Status))
            .ToList();
    }

    private async Task<string?> GetRoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();

    private async Task<bool> GuardAsync(bool managerOnly = false)
    {
        var role = await GetRoleAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager";
        return CompanyId > 0 && (User.IsInRole("SuperAdmin") || (role is not null && PlannerRoles.Contains(role))) && (!managerOnly || CanManage);
    }

    private string ResolveStage() => Request.Path.Value?.ToLowerInvariant() switch
    {
        var p when p?.EndsWith("/mps") == true => "mps",
        var p when p?.EndsWith("/mrp") == true => "mrp",
        var p when p?.EndsWith("/crp") == true => "crp",
        var p when p?.EndsWith("/actuals") == true => "actuals",
        _ => "demand"
    };

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await GuardAsync()) return Forbid();
        Stage = ResolveStage();
        Notice = TempData["PlanningNotice"] as string;
        Products = await db.InventoryItems.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.Sku).ToListAsync();
        Demands = await db.ProductionDemands.AsNoTracking().Where(x => x.CompanyId == CompanyId).OrderBy(x => x.Status).ThenBy(x => x.DueAtUtc).Take(250).ToListAsync();
        Runs = await db.ProductionPlanningRuns.AsNoTracking().Where(x => x.CompanyId == CompanyId).OrderByDescending(x => x.CreatedAtUtc).Take(30).ToListAsync();
        var latestRun = Runs.FirstOrDefault();
        if (latestRun is not null)
        {
            Materials = await db.ProductionMaterialRequirements.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PlanningRunId == latestRun.Id).OrderByDescending(x => x.NetRequirement).Take(500).ToListAsync();
            CapacityLoads = await db.ProductionCapacityLoads.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.PlanningRunId == latestRun.Id).OrderByDescending(x => x.OverloadMinutes).Take(250).ToListAsync();
        }
        WorkCenters = await db.ProductionWorkCenters.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.Code).ToListAsync();
        AvailableMaintenanceAssets = await db.MaintenanceAssets.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.IsActive && x.OperationalStatus == MaintenanceAssetOperationalStatus.InService)
            .OrderBy(x => x.AssetCode).ToListAsync();
        CalendarDays = await db.ProductionPlanningCalendarDays.AsNoTracking().Where(x => x.CompanyId == CompanyId).OrderBy(x => x.WorkDate).Take(120).ToListAsync();
        Routings = await db.ProductionRoutingOperations.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.ProductItemId).ThenBy(x => x.Sequence).Take(500).ToListAsync();
        await LoadActualVarianceAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateDemandAsync()
    {
        if (!await GuardAsync()) return Forbid();
        if (ProductItemId <= 0 || DemandQuantity <= 0 || DemandPriority is < 1 or > 5 || !PersianDateParser.TryParseDate(DemandDueDate, out var dueDate))
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Demand");
        }
        if (!await db.InventoryItems.AnyAsync(x => x.CompanyId == CompanyId && x.Id == ProductItemId && x.IsActive))
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Demand");
        }
        db.ProductionDemands.Add(new ProductionDemand
        {
            CompanyId = CompanyId,
            DemandNumber = "DEM-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant(),
            ProductItemId = ProductItemId, Quantity = DemandQuantity,
            DueAtUtc = DateTime.SpecifyKind(dueDate.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc),
            Priority = DemandPriority, Source = DemandSource,
            SourceReference = string.IsNullOrWhiteSpace(SourceReference) ? null : SourceReference.Trim(),
            CreatedByUserId = UserId
        });
        await db.SaveChangesAsync();
        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
        return Redirect("/Manufacturing/Planning/Demand");
    }

    public async Task<IActionResult> OnPostCreateWorkCenterAsync()
    {
        if (!await GuardAsync(managerOnly: true)) return Forbid();
        if (string.IsNullOrWhiteSpace(WorkCenterCode) || string.IsNullOrWhiteSpace(WorkCenterName) || MinutesPerShift <= 0 || ShiftsPerDay is < 1 or > 4 || WorkingDaysPerWeek is < 1 or > 7)
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Crp");
        }
        var code = WorkCenterCode.Trim().ToUpperInvariant();
        if (await db.ProductionWorkCenters.AnyAsync(x => x.CompanyId == CompanyId && x.Code == code))
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Crp");
        }
        if (WorkCenterMaintenanceAssetId.HasValue && !await db.MaintenanceAssets.AnyAsync(x => x.CompanyId == CompanyId && x.Id == WorkCenterMaintenanceAssetId.Value && x.IsActive && x.OperationalStatus == MaintenanceAssetOperationalStatus.InService))
        {
            TempData["PlanningNotice"] = "Maintenance asset must be active and released for service.";
            return Redirect("/Manufacturing/Planning/Crp");
        }
        db.ProductionWorkCenters.Add(new ProductionWorkCenter { CompanyId = CompanyId, MaintenanceAssetId = WorkCenterMaintenanceAssetId, Code = code, Name = WorkCenterName.Trim(), MinutesPerShift = MinutesPerShift, ShiftsPerDay = ShiftsPerDay, WorkingDaysPerWeek = WorkingDaysPerWeek });
        await db.SaveChangesAsync();
        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
        return Redirect("/Manufacturing/Planning/Crp");
    }

    public async Task<IActionResult> OnPostCreateRoutingAsync()
    {
        if (!await GuardAsync(managerOnly: true)) return Forbid();
        if (RoutingProductItemId <= 0 || RoutingWorkCenterId <= 0 || string.IsNullOrWhiteSpace(OperationCode) || string.IsNullOrWhiteSpace(OperationName) || OperationSequence < 1 || SetupMinutes < 0 || RunMinutesPerUnit <= 0)
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Crp");
        }
        if (!await db.InventoryItems.AnyAsync(x => x.CompanyId == CompanyId && x.Id == RoutingProductItemId && x.IsActive) || !await db.ProductionWorkCenters.AnyAsync(x => x.CompanyId == CompanyId && x.Id == RoutingWorkCenterId && x.IsActive && (x.MaintenanceAssetId == null || db.MaintenanceAssets.Any(a => a.CompanyId == CompanyId && a.Id == x.MaintenanceAssetId.Value && a.IsActive && a.OperationalStatus == MaintenanceAssetOperationalStatus.InService))))
        {
            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
            return Redirect("/Manufacturing/Planning/Crp");
        }
        db.ProductionRoutingOperations.Add(new ProductionRoutingOperation
        {
            CompanyId = CompanyId, ProductItemId = RoutingProductItemId, WorkCenterId = RoutingWorkCenterId,
            OperationCode = OperationCode.Trim().ToUpperInvariant(), OperationName = OperationName.Trim(),
            Sequence = OperationSequence, SetupMinutes = SetupMinutes, RunMinutesPerUnit = RunMinutesPerUnit
        });
        await db.SaveChangesAsync();
        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";
        return Redirect("/Manufacturing/Planning/Crp");
    }
    public async Task<IActionResult> OnPostCalculateMpsAsync()

    {

        if (!await GuardAsync(managerOnly: true)) return Forbid();

        if (!PersianDateParser.TryParseDate(HorizonStart, out var start) ||

            !PersianDateParser.TryParseDate(HorizonEnd, out var end) || end <= start)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Mps");

        }



        var startUtc = DateTime.SpecifyKind(start.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var endUtc = DateTime.SpecifyKind(end.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var demands = await db.ProductionDemands.AsNoTracking()

            .Where(x => x.CompanyId == CompanyId && x.Status != ProductionDemandStatus.Cancelled &&

                        x.DueAtUtc >= startUtc && x.DueAtUtc < endUtc &&

                        x.PlannedQuantity < x.Quantity)

            .OrderBy(x => x.DueAtUtc).ThenBy(x => x.Priority).ToListAsync();



        if (demands.Count == 0)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Mps");

        }



        var approvedBoms = await db.ManufacturingBoms.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.CompanyId == CompanyId && x.Status == ManufacturingBomStatus.Approved && x.ApprovedAtUtc != null)
            .ToListAsync();
        var effectiveBoms = ManufacturingBomEffectiveSelector.SelectForDate(approvedBoms, startUtc);
        var bomInputs = effectiveBoms
            .Select(x => new PlanningBomInput(x.Id, x.ProductItemId, x.OutputQuantity,
                x.Lines.Select(l => new PlanningBomComponentInput(l.ComponentItemId, l.QuantityPerOutput, l.ScrapAllowancePercent)).ToList()))
            .ToList();



        var movements = await db.InventoryMovements.AsNoTracking().Include(x => x.InventoryLot)
            .Where(x => x.CompanyId == CompanyId && x.InventoryLot != null && x.InventoryLot.CompanyId == CompanyId && x.InventoryLot.QualityStatus == InventoryLotQualityStatus.Released && (x.InventoryLot.ExpiryDate == null || x.InventoryLot.ExpiryDate >= DateTime.UtcNow.Date) && x.WarehouseLocation != null && x.WarehouseLocation.CompanyId == CompanyId && x.WarehouseLocation.IsActive)
            .ToListAsync();

        var reservedByItem = await db.ProductionMaterialReservations.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Status == ProductionMaterialReservationStatus.Active)
            .GroupBy(x => x.ComponentItemId)
            .Select(g => new { ItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantity);

        var stock = movements.GroupBy(x => x.InventoryItemId)
            .Select(g => new PlanningStockInput(g.Key,
                g.Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease ? x.Quantity : -x.Quantity),
                reservedByItem.GetValueOrDefault(g.Key))).ToList();



        PlanningCalculationResult calculation;

        try

        {

            calculation = ProductionPlanningCalculator.Calculate(

                demands.Select(x => new PlanningDemandInput(x.Id, x.ProductItemId, x.Quantity, x.PlannedQuantity, x.DueAtUtc, x.Priority)).ToList(),

                bomInputs, stock);

        }

        catch (InvalidOperationException ex)

        {

            TempData["PlanningNotice"] = ex.Message;

            return Redirect("/Manufacturing/Planning/Mps");

        }



        var now = DateTime.UtcNow;

        var run = new ProductionPlanningRun

        {

            CompanyId = CompanyId,

            RunNumber = "MPS-" + now.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant(),

            HorizonStartUtc = startUtc, HorizonEndUtc = endUtc.AddTicks(-1),

            Status = ProductionPlanningRunStatus.Calculated,

            DemandCount = demands.Count,

            TotalDemandQuantity = calculation.TotalDemand,

            PlannedQuantity = calculation.TotalPlanned,

            MaterialShortageQuantity = calculation.Materials.Sum(x => x.NetRequirement),

            CreatedByUserId = UserId, CreatedAtUtc = now, CalculatedAtUtc = now,

            CalculationNotes = "\u0645\u062d\u0627\u0633\u0628\u0647 MPS \u0648 MRP \u0628\u0631 \u0627\u0633\u0627\u0633 BOM \u0645\u0635\u0648\u0628 \u0648 \u0645\u0648\u062c\u0648\u062f\u06cc \u0622\u0632\u0627\u062f \u0627\u0646\u062c\u0627\u0645 \u0634\u062f. \u067e\u06cc\u0634 \u0627\u0632 \u062a\u0623\u06cc\u06cc\u062f\u060c CRP \u0631\u0627 \u0627\u062c\u0631\u0627 \u06a9\u0646\u06cc\u062f."

        };



        await using var tx = await db.Database.BeginTransactionAsync();

        db.ProductionPlanningRuns.Add(run);

        await db.SaveChangesAsync();



        foreach (var line in calculation.Lines)

        {

            var entity = new ProductionPlanningLine

            {

                CompanyId = CompanyId, PlanningRunId = run.Id, DemandId = line.DemandId,

                ProductItemId = line.ProductItemId, BomId = line.BomId,

                DemandQuantity = line.DemandQuantity, PlannedQuantity = line.PlannedQuantity,

                AvailableFinishedQuantity = line.AvailableFinishedQuantity,

                UnplannedQuantity = line.UnplannedQuantity, DueAtUtc = line.DueAtUtc,

                PlannedStartUtc = startUtc, PlannedFinishUtc = line.DueAtUtc, Priority = line.Priority

            };

            db.ProductionPlanningLines.Add(entity);

            await db.SaveChangesAsync();



            foreach (var material in calculation.Materials.Where(x => x.DemandId == line.DemandId))

            {

                db.ProductionMaterialRequirements.Add(new ProductionMaterialRequirement

                {

                    CompanyId = CompanyId, PlanningRunId = run.Id, PlanningLineId = entity.Id,

                    ParentProductItemId = material.ParentProductItemId, ComponentItemId = material.ComponentItemId,

                    BomId = material.BomId, Level = material.Level,

                    GrossRequirement = material.GrossRequirement, AvailableQuantity = material.AvailableQuantity,

                    NetRequirement = material.NetRequirement, ScrapAllowanceQuantity = material.ScrapAllowanceQuantity,

                    RequiredAtUtc = material.RequiredAtUtc

                });

            }

        }

        await db.SaveChangesAsync();

        await tx.CommitAsync();

        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

        return Redirect("/Manufacturing/Planning/Mps");

    }

    public async Task<IActionResult> OnPostSaveCalendarDayAsync()

    {

        if (!await GuardAsync(managerOnly: true)) return Forbid();

        if (!PersianDateParser.TryParseDate(CalendarDate, out var workDate) ||

            CalendarAvailableMinutes < 0 || CalendarAvailableMinutes > 1440 ||

            (!CalendarIsWorkingDay && CalendarAvailableMinutes != 0) ||

            (CalendarIsWorkingDay && CalendarAvailableMinutes <= 0))

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Crp");

        }



        var day = await db.ProductionPlanningCalendarDays.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.WorkDate == workDate);

        if (day is null)

        {

            day = new ProductionPlanningCalendarDay { CompanyId = CompanyId, WorkDate = workDate, CreatedByUserId = UserId };

            db.ProductionPlanningCalendarDays.Add(day);

        }

        day.IsWorkingDay = CalendarIsWorkingDay;

        day.AvailableMinutes = CalendarIsWorkingDay ? CalendarAvailableMinutes : 0m;

        day.ShiftPattern = string.IsNullOrWhiteSpace(CalendarShiftPattern) ? null : CalendarShiftPattern.Trim();

        day.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();

        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

        return Redirect("/Manufacturing/Planning/Crp");

    }

    public async Task<IActionResult> OnPostCalculateCrpAsync()

    {

        if (!await GuardAsync(managerOnly: true)) return Forbid();

        var run = await db.ProductionPlanningRuns.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PlanningRunId);

        if (run is null || run.Status != ProductionPlanningRunStatus.Calculated)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Crp");

        }



        var lines = await db.ProductionPlanningLines.AsNoTracking()

            .Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id).ToListAsync();

        if (lines.Count == 0)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Crp");

        }



        var start = DateOnly.FromDateTime(run.HorizonStartUtc);

        var end = DateOnly.FromDateTime(run.HorizonEndUtc);

        var routingEntities = await db.ProductionRoutingOperations.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.IsActive)
            .ToListAsync();
        var routings = ProductionRoutingEffectiveSelector.SelectForDate(routingEntities, run.HorizonStartUtc)
            .Select(x => new CapacityRouting(x.Id, x.ProductItemId, x.WorkCenterId, x.Sequence, x.SetupMinutes, x.RunMinutesPerUnit))
            .ToList();

        var calendar = await db.ProductionPlanningCalendarDays.AsNoTracking()

            .Where(x => x.CompanyId == CompanyId && x.IsWorkingDay && x.WorkDate >= start && x.WorkDate <= end)

            .Select(x => new { x.WorkDate, x.AvailableMinutes })

            .ToListAsync();

        var centers = await db.ProductionWorkCenters.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive &&
            (x.MaintenanceAssetId == null || db.MaintenanceAssets.Any(a => a.CompanyId == CompanyId && a.Id == x.MaintenanceAssetId.Value && a.IsActive && a.OperationalStatus == MaintenanceAssetOperationalStatus.InService)))

            .Select(x => new { x.Id, ShiftCapacity = x.MinutesPerShift * x.ShiftsPerDay })

            .ToListAsync();

        var calendarWithCenters = centers.SelectMany(center => calendar.Select(day =>

            new CapacityCalendarDay(center.Id, day.WorkDate, Math.Min(center.ShiftCapacity, day.AvailableMinutes))))

            .ToList();



        CapacityPlanningResult result;

        try

        {

            result = ProductionCapacityPlanner.Calculate(

                lines.Where(x => x.PlannedQuantity > 0).Select(x =>

                    new CapacityDemand(x.Id, x.ProductItemId, x.PlannedQuantity, x.DueAtUtc, x.Priority)).ToList(),

                routings, calendarWithCenters, start, end);

        }

        catch (InvalidOperationException ex)

        {

            TempData["PlanningNotice"] = ex.Message;

            return Redirect("/Manufacturing/Planning/Crp");

        }



        var centerCalendar = calendarWithCenters.GroupBy(x => (x.WorkCenterId, x.WorkDate))

            .ToDictionary(g => g.Key, g => g.Sum(x => x.AvailableMinutes));

        var grouped = result.Allocations.GroupBy(x => (x.PlanningLineId, x.WorkCenterId, x.WorkDate))

            .Select(g => new

            {

                g.Key.PlanningLineId, g.Key.WorkCenterId, g.Key.WorkDate,

                Required = g.Sum(x => x.RequiredMinutes),

                Available = centerCalendar.GetValueOrDefault((g.Key.WorkCenterId, g.Key.WorkDate))

            }).ToList();

        var unscheduled = result.Unscheduled.Where(x => x.WorkCenterId > 0).GroupBy(x => (x.PlanningLineId, x.WorkCenterId))

            .Select(g => new

            {

                g.Key.PlanningLineId, g.Key.WorkCenterId, WorkDate = end,

                Required = g.Sum(x => x.UnscheduledMinutes), Available = 0m

            }).ToList();



        await using var tx = await db.Database.BeginTransactionAsync();

        var oldLoads = await db.ProductionCapacityLoads.Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id).ToListAsync();

        db.ProductionCapacityLoads.RemoveRange(oldLoads);

        foreach (var load in grouped.Concat(unscheduled).GroupBy(x => (x.PlanningLineId, x.WorkCenterId, x.WorkDate)))

        {

            var required = load.Sum(x => x.Required);

            var available = load.Min(x => x.Available);

            db.ProductionCapacityLoads.Add(new ProductionCapacityLoad

            {

                CompanyId = CompanyId, PlanningRunId = run.Id,

                PlanningLineId = load.Key.PlanningLineId, WorkCenterId = load.Key.WorkCenterId,

                WorkDateUtc = DateTime.SpecifyKind(load.Key.WorkDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),

                RequiredMinutes = required, AvailableMinutes = available,

                OverloadMinutes = Math.Max(0m, required - available)

            });

        }

        run.CapacityOverloadMinutes = result.Unscheduled.Sum(x => x.UnscheduledMinutes);
        run.UnscheduledOperationCount = result.Unscheduled.Count;
        run.MissingRoutingCount = result.Unscheduled.Count(x => x.RoutingId == 0);

        run.CalculationNotes = (run.CalculationNotes ?? "") + " CRP: " +

            result.Allocations.Count + " allocations; " + result.Unscheduled.Count +

            " unscheduled operations; " + run.CapacityOverloadMinutes + " unscheduled minutes.";

        await db.SaveChangesAsync();

        await tx.CommitAsync();



        TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

        return Redirect("/Manufacturing/Planning/Crp");

    }

    public async Task<IActionResult> OnPostApproveAsync()

    {

        if (!await GuardAsync(managerOnly: true)) return Forbid();

        var run = await db.ProductionPlanningRuns.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PlanningRunId);

        if (run is null || run.Status != ProductionPlanningRunStatus.Calculated)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Mps");

        }



        var lines = await db.ProductionPlanningLines.Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id && x.PlannedQuantity > 0)

            .OrderBy(x => x.DueAtUtc).ThenBy(x => x.Priority).ThenBy(x => x.Id).ToListAsync();

        if (lines.Count == 0)

        {

            TempData["PlanningNotice"] = "\u0639\u0645\u0644\u06cc\u0627\u062a \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0627\u0646\u062c\u0627\u0645 \u0646\u0634\u062f\u061b \u0648\u0631\u0648\u062f\u06cc\u200c\u0647\u0627 \u0648 \u0648\u0636\u0639\u06cc\u062a \u0641\u0639\u0644\u06cc \u0628\u0631\u0646\u0627\u0645\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.";

            return Redirect("/Manufacturing/Planning/Mps");

        }



        var shortageCount = await db.ProductionMaterialRequirements.CountAsync(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id && x.NetRequirement > 0);

        var lineIds = lines.Select(x => x.Id).ToList();

        var coveredLineIds = await db.ProductionCapacityLoads.Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id && lineIds.Contains(x.PlanningLineId))

            .Select(x => x.PlanningLineId).Distinct().ToListAsync();

        var lineBomIds = lines.Select(x => x.BomId).Distinct().ToList();

        var validBoms = await db.ManufacturingBoms
            .Where(x => x.CompanyId == CompanyId && lineBomIds.Contains(x.Id) && x.Status == ManufacturingBomStatus.Approved && x.ApprovedAtUtc != null)
            .Select(x => new { x.Id, x.ProductItemId, x.EffectiveFromUtc })
            .ToListAsync();

        var allLinesHaveEffectiveApprovedBom = lines.All(line => validBoms.Any(bom =>
            bom.Id == line.BomId && bom.ProductItemId == line.ProductItemId && bom.EffectiveFromUtc <= line.PlannedStartUtc));

        var decision = ProductionPlanningApprovalGate.Evaluate(new PlanningApprovalEvidence(

            shortageCount, run.MaterialShortageQuantity, run.CapacityOverloadMinutes,

            run.UnscheduledOperationCount, run.MissingRoutingCount, lines.Count,

            coveredLineIds.Count, allLinesHaveEffectiveApprovedBom));

        if (!decision.CanApprove)
        {
            TempData["PlanningNotice"] = "Approval blocked: " + string.Join(" ", decision.Blockers);
            if (shortageCount > 0 || run.MaterialShortageQuantity > 0)
                return Redirect("/Manufacturing/Planning/Mrp");
            if (run.CapacityOverloadMinutes > 0 || run.UnscheduledOperationCount > 0 || run.MissingRoutingCount > 0 || coveredLineIds.Count < lines.Count)
                return Redirect("/Manufacturing/Planning/Crp");
            return Redirect("/Manufacturing/Planning/Mps");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existingLineIds = await db.ProductionOrders.Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id && x.PlanningLineId != null)
            .Select(x => x.PlanningLineId!.Value).ToListAsync();
        var newLines = lines.Where(x => !existingLineIds.Contains(x.Id)).ToList();
        var demandIds = newLines.Select(x => x.DemandId).Distinct().ToList();
        var demandRows = await db.ProductionDemands.Where(x => x.CompanyId == CompanyId && demandIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        if (newLines.Any(line => !demandRows.TryGetValue(line.DemandId, out var demand) ||
                                 demand.PlannedQuantity + line.PlannedQuantity > demand.Quantity))
        {
            TempData["PlanningNotice"] = "Demand changed after MPS calculation. Recalculate the planning version before approval.";
            return Redirect("/Manufacturing/Planning/Mps");
        }
        foreach (var line in newLines)
        {
            var now = DateTime.UtcNow;
            db.ProductionOrders.Add(new ProductionOrder
            {
                CompanyId = CompanyId,
                OrderNumber = "PO-" + now.ToString("yyyyMMddHHmmss") + "-" + line.Id.ToString("D8"),
                BomId = line.BomId,
                PlanningRunId = run.Id,
                PlanningLineId = line.Id,
                ProductItemId = line.ProductItemId,
                PlannedQuantity = line.PlannedQuantity,
                PlannedStartUtc = line.PlannedStartUtc,
                Status = ProductionOrderStatus.Planned,
                CreatedByUserId = UserId,
                CreatedAtUtc = now
            });
            var demand = demandRows[line.DemandId];
            demand.PlannedQuantity += line.PlannedQuantity;
            demand.Status = demand.PlannedQuantity >= demand.Quantity
                ? ProductionDemandStatus.Planned
                : ProductionDemandStatus.PartiallyPlanned;
        }
        // Reserve actual released stock by lot and warehouse before approving the production plan.
        // The serializable transaction prevents two concurrent approvals from allocating the same free balance.
        await db.SaveChangesAsync();

        var orderRows = await db.ProductionOrders
            .Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id && x.PlanningLineId != null)
            .ToListAsync();
        var orderByLine = orderRows.ToDictionary(x => x.PlanningLineId!.Value);
        var requirements = await db.ProductionMaterialRequirements
            .Where(x => x.CompanyId == CompanyId && x.PlanningRunId == run.Id)
            .ToListAsync();
        var existingReservations = await db.ProductionMaterialReservations
            .Where(x => x.CompanyId == CompanyId && orderRows.Select(o => o.Id).Contains(x.ProductionOrderId))
            .ToListAsync();

        var reservationDemands = requirements
            .GroupBy(x => new { x.PlanningLineId, x.ComponentItemId })
            .Select(g =>
            {
                if (!orderByLine.TryGetValue(g.Key.PlanningLineId, out var order))
                    throw new InvalidOperationException("A planning line has no linked production order.");
                var required = g.Sum(x => x.GrossRequirement);
                var active = existingReservations.Where(x => x.ProductionOrderId == order.Id &&
                    x.ComponentItemId == g.Key.ComponentItemId &&
                    x.Status == ProductionMaterialReservationStatus.Active).Sum(x => x.Quantity);
                return new ReservationDemand(order.Id, g.Key.ComponentItemId,
                    Math.Max(0m, required - active), g.Min(x => x.RequiredAtUtc));
            })
            .Where(x => x.Quantity > 0m)
            .ToList();

        if (reservationDemands.Count > 0)
        {
            var costingPolicy = await db.CompanyCostingPolicies.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.IsActive)
                .OrderByDescending(x => x.EffectiveFromUtc)
                .FirstOrDefaultAsync();
            var pickingMethod = costingPolicy?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual;
            var componentIds = reservationDemands.Select(x => x.ComponentItemId).Distinct().ToList();
            var todayUtc = DateTime.UtcNow.Date;
            var lots = await db.InventoryLots
                .Where(x => x.CompanyId == CompanyId && componentIds.Contains(x.InventoryItemId) &&
                    x.QualityStatus == InventoryLotQualityStatus.Released &&
                    (x.ExpiryDate == null || x.ExpiryDate >= todayUtc))
                .ToListAsync();
            var lotIds = lots.Select(x => x.Id).ToList();
            var locations = await db.WarehouseLocations.Where(x => x.CompanyId == CompanyId && x.IsActive).ToListAsync();
            var movementsForLots = await db.InventoryMovements
                .Where(x => x.CompanyId == CompanyId && x.InventoryLotId != null && lotIds.Contains(x.InventoryLotId.Value))
                .ToListAsync();
            var activeLotReservations = await db.ProductionMaterialReservations
                .Where(x => x.CompanyId == CompanyId && x.Status == ProductionMaterialReservationStatus.Active &&
                    lotIds.Contains(x.InventoryLotId))
                .ToListAsync();

            var lotStock = new List<ReservationLotStock>();
            foreach (var lot in lots)
            foreach (var location in locations)
            {
                var inbound = movementsForLots.Where(x => x.InventoryLotId == lot.Id &&
                    x.WarehouseLocationId == location.Id &&
                    (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease))
                    .Sum(x => x.Quantity);
                var outbound = movementsForLots.Where(x => x.InventoryLotId == lot.Id &&
                    x.WarehouseLocationId == location.Id &&
                    (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease))
                    .Sum(x => x.Quantity);
                var reserved = activeLotReservations.Where(x => x.InventoryLotId == lot.Id &&
                    x.WarehouseLocationId == location.Id).Sum(x => x.Quantity);
                var available = inbound - outbound - reserved;
                if (available > 0m)
                    lotStock.Add(new ReservationLotStock(lot.Id, lot.InventoryItemId, location.Id,
                        available, lot.ReceivedAtUtc, lot.ExpiryDate));
            }

            if (pickingMethod != InventoryPickingMethod.Manual)
            {
            ProductionMaterialReservationPlan reservationPlan;
            try
            {
                reservationPlan = ProductionMaterialReservationPlanner.Allocate(
                    reservationDemands, lotStock, pickingMethod);
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                TempData["PlanningNotice"] = ex.Message;
                return Redirect("/Manufacturing/Planning/Mrp");
            }

            if (!reservationPlan.IsComplete)
            {
                await tx.RollbackAsync();
                TempData["PlanningNotice"] = "Material stock changed or is not sufficient for lot-level reservation. Recalculate MRP and review warehouse balances.";
                return Redirect("/Manufacturing/Planning/Mrp");
            }

            foreach (var allocation in reservationPlan.Allocations)
            {
                var existing = existingReservations.SingleOrDefault(x =>
                    x.ProductionOrderId == allocation.ProductionOrderId &&
                    x.ComponentItemId == allocation.ComponentItemId &&
                    x.InventoryLotId == allocation.InventoryLotId &&
                    x.WarehouseLocationId == allocation.WarehouseLocationId);
                if (existing is not null)
                {
                    if (existing.Status == ProductionMaterialReservationStatus.Consumed)
                        throw new InvalidOperationException("Consumed material reservation cannot be reactivated.");
                    existing.Quantity = existing.Status == ProductionMaterialReservationStatus.Active
                        ? existing.Quantity + allocation.Quantity
                        : allocation.Quantity;
                    existing.Status = ProductionMaterialReservationStatus.Active;
                    existing.ReleasedAtUtc = null;
                    existing.ConsumedAtUtc = null;
                    existing.ReservedAtUtc = DateTime.UtcNow;
                }
                else
                {
                    db.ProductionMaterialReservations.Add(new ProductionMaterialReservation
                    {
                        CompanyId = CompanyId,
                        ProductionOrderId = allocation.ProductionOrderId,
                        ComponentItemId = allocation.ComponentItemId,
                        InventoryLotId = allocation.InventoryLotId,
                        WarehouseLocationId = allocation.WarehouseLocationId,
                        Quantity = allocation.Quantity,
                        Status = ProductionMaterialReservationStatus.Active,
                        CreatedByUserId = UserId,
                        ReservedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

            }
        run.Status = ProductionPlanningRunStatus.Approved;
        run.ApprovedByUserId = UserId;
        run.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["PlanningNotice"] = "\u0646\u0633\u062e\u0647 \u0628\u0631\u0646\u0627\u0645\u0647 \u062a\u0623\u06cc\u06cc\u062f \u0634\u062f \u0648 \u0633\u0641\u0627\u0631\u0634\u200c\u0647\u0627\u06cc \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc\u200c\u0634\u062f\u0647 \u0627\u06cc\u062c\u0627\u062f \u0634\u062f\u0646\u062f\u061b \u0631\u0632\u0631\u0648 \u0645\u0648\u0627\u062f \u0648 \u0622\u0632\u0627\u062f\u0633\u0627\u0632\u06cc \u0633\u0641\u0627\u0631\u0634\u060c \u0645\u0631\u0627\u062d\u0644 \u062c\u062f\u0627\u06af\u0627\u0646\u0647 \u0647\u0633\u062a\u0646\u062f.";
        return Redirect("/Manufacturing/Planning/Mps");
    }
}
