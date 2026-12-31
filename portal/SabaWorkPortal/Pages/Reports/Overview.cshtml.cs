using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class OverviewModel(PortalDbContext db, MenuPermissionService menuPermissions, IConfiguration configuration, TadbirSalesBridgeClient tadbirSales) : PageModel
{
    public sealed record RequestStatusRow(string Status, int Count);
    public sealed record RecentRequestRow(string Code, string Subject, string Department, string Status, string Priority, string CreatedAtPersian);
    public sealed record PriorityRow(string Priority, int Count);
    public sealed record ProductionStatusSlice(string Label, int Count, int Percent);
    public sealed record DepartmentRow(string Department, int Count, int Percent);
    public sealed record PersonnelStatusSlice(string Label, int Count);
    public sealed record MonthlyFinancialTrend(int Month, string MonthLabel, decimal? NetSales, decimal? CostOfGoodsSold, decimal? OperatingProfit,
        decimal? PreviousYearNetSales, decimal? PreviousYearCostOfGoodsSold, decimal? PreviousYearOperatingProfit);
    public sealed record OperationalMonthlyTrend(int Month, string MonthLabel,
        int ProductionCurrent, int ProductionPrevious,
        int PurchaseCurrent, int PurchasePrevious,
        int SalesCurrent, int SalesPrevious,
        int RequestsCurrent, int RequestsPrevious);
    public sealed record MonthlyComparison(string CurrentMonthLabel, string PreviousMonthLabel,
        int ProductionCurrent, int ProductionPrevious, int PurchaseCurrent, int PurchasePrevious,
        int SalesCurrent, int SalesPrevious, int RequestsCurrent, int RequestsPrevious);
    public MonthlyComparison? MonthComparison { get; private set; }
    public IReadOnlyList<OperationalMonthlyTrend> OperationalTrend { get; private set; } = [];
    public int TrendThroughMonth { get; private set; }
    public IReadOnlyList<MonthlyFinancialTrend> FinancialTrend { get; private set; } = [];
    public IReadOnlyList<int> AvailableFiscalYears { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public int? SelectedFiscalYear { get; set; }
    public IReadOnlyList<DepartmentRow> DepartmentBreakdown { get; private set; } = [];
    public IReadOnlyList<PersonnelStatusSlice> PersonnelStatusBreakdown { get; private set; } = [];
    public int TotalPersonnel { get; private set; }
    public int ActivePersonnel { get; private set; }
    public int FormerPersonnel { get; private set; }
    public int PersonnelStatusReview { get; private set; }
    public int NewHiresLast30Days { get; private set; }
    public IReadOnlyList<RequestStatusRow> RequestStatuses { get; private set; } = [];
    public IReadOnlyList<RecentRequestRow> RecentRequests { get; private set; } = [];
    public IReadOnlyList<PriorityRow> RequestPriorities { get; private set; } = [];
    public int TotalRequests { get; private set; }
    public int OpenRequests { get; private set; }
    public int CriticalRequests { get; private set; }
    public int UnassignedRequests { get; private set; }
    public int PendingCommercialApprovals { get; private set; }
    public int PendingFinanceApprovals { get; private set; }
    public int ActiveProjects { get; private set; }
    public int ProductionOpenOrders { get; private set; }
    public int PurchaseOrderCount { get; private set; }
    public int InventoryItemCount { get; private set; }
    public int PurchaseRequestCount { get; private set; }
    public int InventoryMovementCount { get; private set; }
    public int MaintenanceAssetCount { get; private set; }
    public int MaintenanceWorkOrderCount { get; private set; }
    public int ProductionInProgressOrders { get; private set; }
    public int ProductionQualityHoldOrders { get; private set; }
    public int ProductionApprovedBoms { get; private set; }
    public string ProductionGoodQuantitySummary { get; private set; } = "—";
    public string ProductionScrapQuantitySummary { get; private set; } = "—";
    public string ProductionYieldSummary { get; private set; } = "—";
    public IReadOnlyList<ProductionStatusSlice> ProductionStatusBreakdown { get; private set; } = [];
    public int OverdueTasks { get; private set; }
    public int OpenTasks { get; private set; }
    public int OverdueFollowUps { get; private set; }
    public int FollowUpsToday { get; private set; }
    public int OpenOpportunities { get; private set; }
    public decimal WeightedPipeline { get; private set; }
    public string CurrencyCode { get; private set; } = "واحد پول ثبت‌شده در فرصت‌ها";
    public bool TadbirSalesConnected { get; private set; }
    public int TadbirFiscalPeriodId { get; private set; }
    public string TadbirSalesStatus { get; private set; } = "اتصال زنده منبع فروش برای سال انتخاب‌شده تنظیم نشده است";
    public long TadbirInvoiceCount { get; private set; }
    public long TadbirSalesOrderCount { get; private set; }
    public long TadbirCustomerCount { get; private set; }
    public long TadbirProductCount { get; private set; }
    public long TadbirShipmentCount { get; private set; }
    public long TadbirSettlementCount { get; private set; }
    public long TadbirReceiptCount { get; private set; }
    public long TadbirContractCount { get; private set; }
    public long TadbirReturnLinkCount { get; private set; }
    public sealed record TadbirMonthlySalesRow(int Month, string MonthLabel, long InvoiceCount, decimal InvoiceTotal, decimal DiscountTotal);
    public sealed record TadbirTopCustomerRow(int CustomerId, string CustomerName, long InvoiceCount, decimal InvoiceTotal);
    public sealed record TadbirTopProductRow(string ProductCode, string ProductName, decimal Quantity, decimal NetSales);
    public IReadOnlyList<TadbirMonthlySalesRow> TadbirMonthlySales { get; private set; } = [];
    public IReadOnlyList<TadbirTopCustomerRow> TadbirTopCustomers { get; private set; } = [];
    public IReadOnlyList<TadbirTopProductRow> TadbirTopProducts { get; private set; } = [];
    public AuditedFinancialFigureSet? FinancialSnapshot { get; private set; }
    public int FinancialFiscalYear { get; private set; }
    public string FinancialSnapshotStatus { get; private set; } = "اطلاعات دفتر کل برای این سال در دسترس نیست";
    public string DataRefreshedAtPersian { get; private set; } = "-";
    public sealed record HeavyTransactionRow(int Id, string Number, DateOnly JournalDate, decimal Amount, DateTime? PostedAtUtc, string PostedAtPersian, string Description);
    public HeavyTransactionRow? HeavyTransactionToday { get; private set; }
    public HeavyTransactionRow? HeavyTransactionMonth { get; private set; }
    public HeavyTransactionRow? HeavyTransactionYear { get; private set; }
    public decimal HeavyTransactionThresholdRial { get; private set; }
    public int FinanceJournalTotalCount { get; private set; }
    public int FinancePostedJournalCount { get; private set; }
    public int FinanceUnbalancedPostedJournalCount { get; private set; }
    public bool FinanceJournalInfrastructureReady { get; private set; }


    private const long MaxDashboardExcelBytes = 10 * 1024 * 1024;
    private static readonly JsonSerializerOptions DashboardExcelJsonOptions = new(JsonSerializerDefaults.Web);
    public sealed record DashboardExcelImport(string Id, string OriginalFileName, long SizeBytes,
        DateTime UploadedAtUtc, string Sha256, string UploadedByUserId,
        IReadOnlyList<ManagementDashboardMetric> Metrics);
    public DashboardExcelImport? LatestDashboardImport { get; private set; }
    public string? DashboardExcelNotice { get; private set; }
    public string? DashboardExcelError { get; private set; }
    [BindProperty] public IFormFile? DashboardExcelFile { get; set; }

    [BindProperty(SupportsGet = true)] public int? TimeZoneOffsetMinutes { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return Forbid();

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(cancellationToken);
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        if (role is null && !isSuperAdmin)
            return Forbid();

        // Company admins retain access; delegated executives/managers may view the dashboard
        // when the Reports menu is explicitly available to their role.
        var allowedMenus = await menuPermissions.GetAllowedMenuKeysAsync(User, cancellationToken);
        if (!isSuperAdmin && role != "CompanyAdmin" && !allowedMenus.Contains("Reports"))
            return Forbid();

        var now = DateTime.UtcNow;
        var offsetMinutes = TimeZoneOffsetMinutes ?? 0;
        if (offsetMinutes is < -840 or > 840) return BadRequest("اختلاف ساعت مرورگر معتبر نیست.");
        // Apply one Persian fiscal-year window to time-based operational indicators.
        // Browser offset converts local Jalali midnight boundaries to persisted UTC.
        var localNow = now.AddMinutes(-offsetMinutes);
        var persianCalendar = new PersianCalendar();
        var currentFiscalYear = persianCalendar.GetYear(localNow);
        AvailableFiscalYears = Enumerable.Range(Math.Max(1399, currentFiscalYear - 6),
            currentFiscalYear - Math.Max(1399, currentFiscalYear - 6) + 1).Reverse().ToArray();
        FinancialFiscalYear = SelectedFiscalYear ?? currentFiscalYear;
        if (FinancialFiscalYear < 1399 || FinancialFiscalYear > currentFiscalYear)
            return BadRequest("سال مالی انتخاب‌شده معتبر نیست.");
        SelectedFiscalYear = FinancialFiscalYear;
        var localPeriodStart = persianCalendar.ToDateTime(FinancialFiscalYear, 1, 1, 0, 0, 0, 0);
        var localPeriodEnd = persianCalendar.ToDateTime(FinancialFiscalYear + 1, 1, 1, 0, 0, 0, 0);
        var periodStartUtc = DateTime.SpecifyKind(localPeriodStart.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var periodEndUtc = DateTime.SpecifyKind(localPeriodEnd.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var localDayStartUtc = DateTime.SpecifyKind(localNow.Date.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var nextLocalDayStartUtc = localDayStartUtc.AddDays(1);
        await LoadHeavyTransactionsAsync(companyId.Value, localNow, offsetMinutes, cancellationToken);
        await LoadAccountingJournalReadinessAsync(companyId.Value, cancellationToken);
        FinancialSnapshot = await AuditedReportLedgerSnapshotService.GetAsync(
            db, companyId.Value, FinancialFiscalYear, cancellationToken);
        FinancialSnapshotStatus = FinancialSnapshot is null
            ? "برای این سال داده دفتر کل یا نگاشت تحلیلی کافی ثبت نشده است"
            : "محاسبه‌شده از اسناد قطعی دفتر کل شرکت فعال";
        await LoadTadbirSalesSummaryAsync(cancellationToken);
        await LoadFinancialTrendAsync(companyId.Value, FinancialFiscalYear, cancellationToken);
        await LoadOperationalTrendAsync(companyId.Value, FinancialFiscalYear, currentFiscalYear, persianCalendar.GetMonth(localNow), offsetMinutes, cancellationToken);
        await LoadTadbirSalesManagementAsync(cancellationToken);
        var requests = db.ServiceRequests.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value
                && x.CreatedAt >= periodStartUtc && x.CreatedAt < periodEndUtc);
                var requestSummary = await requests.GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Open = group.Count(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته),
                Critical = group.Count(x => x.Priority == TicketPriority.فوری && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته),
                Unassigned = group.Count(x => x.AssignedTechnicianId == null || x.AssignedTechnicianId == "")
            }).SingleOrDefaultAsync(cancellationToken);
        TotalRequests = requestSummary?.Total ?? 0;
        OpenRequests = requestSummary?.Open ?? 0;
        CriticalRequests = requestSummary?.Critical ?? 0;
        UnassignedRequests = requestSummary?.Unassigned ?? 0;
        var requestStatusCounts = await requests.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(cancellationToken);
        RequestStatuses = requestStatusCounts
            .Select(x => new RequestStatusRow(x.Status.ToString(), x.Count)).ToList();
        var recentRequestRows = await requests
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(8)
            .Select(x => new { x.TicketCode, x.Subject, x.Department, x.Status, x.Priority, x.CreatedAt })
            .ToListAsync(cancellationToken);
        RecentRequests = recentRequestRows.Select(x => new RecentRequestRow(
            x.TicketCode, x.Subject, x.Department, x.Status.ToString(), x.Priority.ToString(),
            FormatPersianDateTime(DateTime.SpecifyKind(x.CreatedAt, DateTimeKind.Utc)))).ToList();
        var requestPriorityCounts = await requests.GroupBy(x => x.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(cancellationToken);
        RequestPriorities = requestPriorityCounts
            .Select(x => new PriorityRow(x.Priority.ToString(), x.Count)).ToList();

        var projectsInPeriod = db.Projects.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value
                && x.DateStart < periodEndUtc && (x.DateEnd == null || x.DateEnd >= periodStartUtc));
        var projectIdsInPeriod = projectsInPeriod.Select(x => x.Id);
        var tasks = db.ProjectTasks.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value && projectIdsInPeriod.Contains(x.ProjectId));
                var taskSummary = await tasks.GroupBy(_ => 1)
            .Select(group => new
            {
                Open = group.Count(x => x.Status != "تکمیل‌شده"),
                Overdue = group.Count(x => x.Status != "تکمیل‌شده"
            && x.DueAt != null && x.DueAt >= periodStartUtc && x.DueAt < periodEndUtc && x.DueAt < now)
            }).SingleOrDefaultAsync(cancellationToken);
        OpenTasks = taskSummary?.Open ?? 0;
        OverdueTasks = taskSummary?.Overdue ?? 0;
        ActiveProjects = await projectsInPeriod.CountAsync(x => x.Status != "تکمیل‌شده", cancellationToken);
        PurchaseOrderCount = await db.PurchaseOrders.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value && x.CreatedAtUtc >= periodStartUtc && x.CreatedAtUtc < periodEndUtc,
            cancellationToken);
        InventoryItemCount = await db.InventoryItems.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value, cancellationToken);
        InventoryMovementCount = await db.InventoryMovements.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value && x.OccurredAtUtc >= periodStartUtc && x.OccurredAtUtc < periodEndUtc,
            cancellationToken);
        PurchaseRequestCount = await db.PurchaseRequests.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value && x.CreatedAtUtc >= periodStartUtc && x.CreatedAtUtc < periodEndUtc,
            cancellationToken);
        MaintenanceAssetCount = await db.MaintenanceAssets.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value, cancellationToken);
        MaintenanceWorkOrderCount = await db.MaintenanceWorkOrders.AsNoTracking().CountAsync(
            x => x.CompanyId == companyId.Value && x.OpenedAtUtc >= periodStartUtc && x.OpenedAtUtc < periodEndUtc,
            cancellationToken);
        var productionOrders = db.ProductionOrders.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value
                && x.CreatedAtUtc >= periodStartUtc && x.CreatedAtUtc < periodEndUtc);
        var productionStatusCounts = await productionOrders
            .GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);
        ProductionOpenOrders = productionStatusCounts
            .Where(x => x.Status == ProductionOrderStatus.Planned
                || x.Status == ProductionOrderStatus.Released
                || x.Status == ProductionOrderStatus.InProgress)
            .Sum(x => x.Count);
        ProductionInProgressOrders = productionStatusCounts
            .Where(x => x.Status == ProductionOrderStatus.InProgress).Sum(x => x.Count);
        ProductionQualityHoldOrders = productionStatusCounts
            .Where(x => x.Status == ProductionOrderStatus.QualityHold).Sum(x => x.Count);
        var totalProductionOrders = productionStatusCounts.Sum(x => x.Count);
        ProductionStatusBreakdown = productionStatusCounts
            .Select(x => new ProductionStatusSlice(
                ProductionStatusLabel(x.Status),
                x.Count,
                totalProductionOrders == 0 ? 0 : (int)Math.Round(x.Count * 100d / totalProductionOrders)))
            .ToList();
        var productionUnitSummary = await productionOrders
            .Where(x => x.Status != ProductionOrderStatus.Cancelled)
            .Join(db.InventoryItems.AsNoTracking(),
                order => new { order.CompanyId, Id = order.ProductItemId },
                item => new { item.CompanyId, Id = item.Id },
                (order, item) => new { item.Unit, order.GoodQuantity, order.ScrapQuantity })
            .GroupBy(x => x.Unit)
            .Select(group => new
            {
                Unit = group.Key,
                Good = group.Sum(x => x.GoodQuantity),
                Scrap = group.Sum(x => x.ScrapQuantity)
            })
            .OrderBy(x => x.Unit)
            .ToListAsync(cancellationToken);
        ProductionGoodQuantitySummary = productionUnitSummary.Count == 0
            ? "—"
            : string.Join(" · ", productionUnitSummary.Select(x => $"{x.Good:N2} {x.Unit}"));
        ProductionScrapQuantitySummary = productionUnitSummary.Count == 0
            ? "—"
            : string.Join(" · ", productionUnitSummary.Select(x => $"{x.Scrap:N2} {x.Unit}"));
        var yieldByUnit = productionUnitSummary
            .Where(x => x.Good + x.Scrap > 0m)
            .Select(x => $"{x.Unit}: {Math.Round(x.Good * 100m / (x.Good + x.Scrap), 1):N1}%")
            .ToList();
        ProductionYieldSummary = yieldByUnit.Count == 0 ? "—" : string.Join(" · ", yieldByUnit);
        ProductionApprovedBoms = await db.ManufacturingBoms.AsNoTracking()
            .CountAsync(x => x.CompanyId == companyId.Value
                && x.Status == ManufacturingBomStatus.Approved, cancellationToken);
        // HR indicators are read from the portal's own tenant-scoped personnel records.
        // Tadbir remains an external finance source and is not a dependency for HR reporting.
        var personnel = db.Personnel.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value);
                var hireDateFloor = DateOnly.FromDateTime(now.AddDays(-30));
        var personnelSummary = await personnel.GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Active = group.Count(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active),
                Former = group.Count(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated),
                Review = group.Count(x => !x.EmploymentStatusConfirmed),
                NewHires = group.Count(x => x.HireDate != null && x.HireDate >= hireDateFloor)
            }).SingleOrDefaultAsync(cancellationToken);
        TotalPersonnel = personnelSummary?.Total ?? 0;
        ActivePersonnel = personnelSummary?.Active ?? 0;
        FormerPersonnel = personnelSummary?.Former ?? 0;
        PersonnelStatusReview = personnelSummary?.Review ?? 0;
        NewHiresLast30Days = personnelSummary?.NewHires ?? 0;
        var personnelStatusRows = await personnel
            .GroupBy(x => x.EmploymentStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .OrderBy(x => x.Status)
            .ToListAsync(cancellationToken);
        PersonnelStatusBreakdown = personnelStatusRows.Select(x => new PersonnelStatusSlice(
            x.Status switch
            {
                PersonnelEmploymentStatus.Active => "همکاری فعال",
                PersonnelEmploymentStatus.OnLeave => "مرخصی",
                PersonnelEmploymentStatus.Suspended => "تعلیق همکاری",
                PersonnelEmploymentStatus.Terminated => "خاتمه همکاری",
                PersonnelEmploymentStatus.Inactive => "غیرفعال",
                PersonnelEmploymentStatus.PendingReview => "نیازمند تعیین وضعیت",
                _ => "سایر وضعیت‌ها"
            }, x.Count)).ToList();
var departmentRows = await personnel
            .GroupBy(x => x.Department == "" ? "\u0628\u062f\u0648\u0646 \u0648\u0627\u062d\u062f \u0633\u0627\u0632\u0645\u0627\u0646\u06cc" : x.Department)
            .Select(g => new { Department = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Department)
            .Take(7).ToListAsync(cancellationToken);
        var largestDepartment = departmentRows.Select(x => x.Count).DefaultIfEmpty(0).Max();
        DepartmentBreakdown = departmentRows
            .Select(x => new DepartmentRow(x.Department, x.Count,
                largestDepartment == 0 ? 0 : Math.Max(6, (int)Math.Round(x.Count * 100d / largestDepartment))))
            .ToList();

        var customers = db.CrmCustomers.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value);
                var customerSummary = await customers.GroupBy(_ => 1)
            .Select(group => new
            {
                Overdue = group.Count(x => x.NextFollowUpAt != null
            && x.NextFollowUpAt >= periodStartUtc && x.NextFollowUpAt < periodEndUtc
            && x.NextFollowUpAt <= now && x.Status != CrmCustomerStatus.Inactive),
                Today = group.Count(x => x.NextFollowUpAt >= localDayStartUtc
            && x.NextFollowUpAt < nextLocalDayStartUtc && x.Status != CrmCustomerStatus.Inactive)
            }).SingleOrDefaultAsync(cancellationToken);
        OverdueFollowUps = customerSummary?.Overdue ?? 0;
        FollowUpsToday = customerSummary?.Today ?? 0;

        var pendingQuotations = db.CrmQuotations.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value);
                var quotationSummary = await pendingQuotations.GroupBy(_ => 1)
            .Select(group => new
            {
                Commercial = group.Count(x => x.Status == CrmQuotationStatus.PendingCommercialApproval),
                Finance = group.Count(x => x.Status == CrmQuotationStatus.PendingFinanceApproval)
            }).SingleOrDefaultAsync(cancellationToken);
        PendingCommercialApprovals = quotationSummary?.Commercial ?? 0;
        PendingFinanceApprovals = quotationSummary?.Finance ?? 0;

        var opportunities = db.CrmOpportunities.AsNoTracking()
            .Where(x => x.CompanyId == companyId.Value
                && x.CreatedAtUtc >= periodStartUtc && x.CreatedAtUtc < periodEndUtc
                && x.Stage != CrmOpportunityStage.Won && x.Stage != CrmOpportunityStage.Lost);
                var opportunitySummary = await opportunities.GroupBy(_ => 1)
            .Select(group => new
            {
                Open = group.Count(),
                Weighted = group.Sum(x => x.Amount == null ? 0m
                    : x.Amount.Value * x.ProbabilityPercent / 100m)
            }).SingleOrDefaultAsync(cancellationToken);
        OpenOpportunities = opportunitySummary?.Open ?? 0;
        var weightedPipelineAmount = opportunitySummary?.Weighted ?? 0m;
        // Do not add values from different currencies. The pipeline total is shown only
        // when every open opportunity has the same currency code.
        var currencies = await opportunities.Where(x => x.Amount != null)
            .Select(x => x.CurrencyCode).Distinct().OrderBy(x => x).Take(2).ToListAsync(cancellationToken);
        if (currencies.Count == 1 && !string.IsNullOrWhiteSpace(currencies[0]))
        {
            CurrencyCode = currencies[0]!;
            WeightedPipeline = weightedPipelineAmount;
        }
        else if (currencies.Count == 0)
        {
            WeightedPipeline = 0;
            CurrencyCode = "مبلغ ثبت نشده";
        }
        else
        {
            CurrencyCode = "چندارزی؛ جمع نمایش داده نمی‌شود";
            WeightedPipeline = 0;
        }

        DataRefreshedAtPersian = FormatPersianDateTime(DateTime.UtcNow);
        await LoadLatestDashboardImportAsync(companyId.Value, cancellationToken);
        return Page();
    }


    private async Task LoadAccountingJournalReadinessAsync(int companyId, CancellationToken ct)
    {
        var journals = db.FinanceJournals.AsNoTracking().Where(x => x.CompanyId == companyId);
        var summary = await journals.GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Posted = group.Count(x => x.Status == FinanceJournalStatus.Posted),
                Unbalanced = group.Count(x => x.Status == FinanceJournalStatus.Posted
                    && x.TotalDebit != x.TotalCredit)
            }).SingleOrDefaultAsync(ct);
        FinanceJournalTotalCount = summary?.Total ?? 0;
        FinancePostedJournalCount = summary?.Posted ?? 0;
        FinanceUnbalancedPostedJournalCount = summary?.Unbalanced ?? 0;
        FinanceJournalInfrastructureReady = FinanceJournalTotalCount > 0
            && FinancePostedJournalCount > 0 && FinanceUnbalancedPostedJournalCount == 0;
    }
    public object BuildDashboardAnalyticsPayload()
    {
        var finance = FinancialSnapshot;
        var financialRatios = finance is null
            ? Array.Empty<(string Code, string Title, decimal? Value, string Description, string Formula)>()
            : new[]
            {
                (Code: "debt-assets", Title: "نسبت بدهی", Value: finance.TotalAssets > 0 ? (decimal?)(finance.TotalLiabilities / finance.TotalAssets * 100m) : null, Description: "بدهی‌ها به کل دارایی‌ها", Formula: "جمع بدهی‌ها ÷ جمع دارایی‌ها × ۱۰۰"),
                (Code: "equity-assets", Title: "نسبت حقوق مالکانه", Value: finance.TotalAssets > 0 ? (decimal?)(finance.TotalEquity / finance.TotalAssets * 100m) : null, Description: "حقوق مالکانه به کل دارایی‌ها", Formula: "حقوق مالکانه ÷ جمع دارایی‌ها × ۱۰۰"),
                (Code: "net-margin", Title: "حاشیه سود خالص", Value: finance.NetSales != 0 ? (decimal?)(finance.NetProfit / Math.Abs(finance.NetSales) * 100m) : null, Description: "سود خالص به فروش خالص", Formula: "سود خالص ÷ قدرمطلق فروش خالص × ۱۰۰"),
                (Code: "gross-margin", Title: "حاشیه سود ناخالص", Value: finance.NetSales != 0 ? (decimal?)((finance.NetSales - finance.CostOfGoodsSold) / Math.Abs(finance.NetSales) * 100m) : null, Description: "فروش پس از کسر بهای تمام‌شده", Formula: "(فروش خالص − بهای تمام‌شده) ÷ قدرمطلق فروش خالص × ۱۰۰")
            };

        return new
        {
            page = "dashboard",
            fiscalYear = FinancialFiscalYear,
            previousFiscalYear = FinancialFiscalYear - 1,
            throughMonth = TrendThroughMonth,
            refreshedAt = DataRefreshedAtPersian,
            metrics = new[]
            {
                new { label = "فروش خالص", value = (decimal?)finance?.NetSales, unit = "ریال · دفتر کل قطعی", href = "/Finance/Statements", tone = "finance" },
                new { label = "سود خالص", value = (decimal?)finance?.NetProfit, unit = "ریال · دفتر کل قطعی", href = "/Finance/Statements", tone = "finance" },
                new { label = "سفارش باز تولید", value = (decimal?)ProductionOpenOrders, unit = "سفارش · پورتال", href = "/Manufacturing/Orders", tone = "operations" },
                new { label = "سفارش‌های خرید", value = (decimal?)PurchaseOrderCount, unit = "سفارش · سال مالی انتخاب‌شده", href = "/Procurement/Orders", tone = "procurement" },
                new { label = "اقلام انبار", value = (decimal?)InventoryItemCount, unit = "قلم کالا و مواد", href = "/Warehouse", tone = "inventory" },
                new { label = "درخواست‌های باز", value = (decimal?)OpenRequests, unit = "درخواست سازمانی", href = "/Requests", tone = "operations" },
                new { label = "پرسنل فعال", value = (decimal?)ActivePersonnel, unit = "نفر · پرونده پرسنلی", href = "/Personnel/Analytics", tone = "people" },
                new { label = "دستورکار تعمیرات", value = (decimal?)MaintenanceWorkOrderCount, unit = "دستورکار · سال جاری", href = "/Maintenance/WorkOrders", tone = "operations" },
                new { label = "فاکتورهای فروش", value = TadbirSalesConnected ? (decimal?)TadbirInvoiceCount : (decimal?)null, unit = TadbirSalesConnected ? "سند فروش متصل" : TadbirSalesStatus, href = "/Sales/Registers?kind=invoices", tone = "sales" }
            },
            domainGroups = new[]
            {
                new
                {
                    key = "finance", title = "مالی و سودآوری", subtitle = "دفتر کل قطعی · مبالغ به ریال",
                    summary = "مبنای شاخص‌ها اسناد قطعی و صورت‌های مالی شرکت فعال است؛ ارقام تخمینی جایگزین داده حسابداری نمی‌شوند.",
                    metrics = new[]
                    {
                        new { label = "فروش خالص", value = (decimal?)finance?.NetSales, unit = "ریال", href = "/Finance/Statements", tone = "finance" },
                        new { label = "بهای تمام‌شده", value = (decimal?)finance?.CostOfGoodsSold, unit = "ریال", href = "/Finance/Costing", tone = "finance" },
                        new { label = "سود خالص", value = (decimal?)finance?.NetProfit, unit = "ریال", href = "/Finance/Statements", tone = "finance" },
                        new { label = "جمع دارایی‌ها", value = (decimal?)finance?.TotalAssets, unit = "ریال", href = "/Finance/Statements", tone = "finance" }
                    }
                },
                new
                {
                    key = "procurement", title = "خرید و تأمین", subtitle = "سفارش‌های خرید و زنجیره تأمین",
                    summary = "شاخص‌ها از سفارش‌های خرید ثبت‌شده در پورتال و در محدوده سال مالی انتخاب‌شده محاسبه می‌شوند.",
                    metrics = new[]
                    {
                        new { label = "درخواست خرید", value = (decimal?)PurchaseRequestCount, unit = "درخواست · سال جاری", href = "/Procurement/Requests", tone = "procurement" },
                        new { label = "سفارش خرید", value = (decimal?)PurchaseOrderCount, unit = "سفارش · سال جاری", href = "/Procurement/Orders", tone = "procurement" }
                    }
                },
                new
                {
                    key = "inventory", title = "انبار و موجودی", subtitle = "کالاها و مواد اولیه",
                    summary = "تعداد اقلام شناسنامه‌دار انبار در شرکت فعال؛ موجودی مقداری و ارزش ریالی فقط پس از محاسبه از گردش‌ها نمایش داده می‌شود.",
                    metrics = new[]
                    {
                        new { label = "اقلام ثبت‌شده", value = (decimal?)InventoryItemCount, unit = "قلم", href = "/Warehouse", tone = "inventory" },
                        new { label = "گردش انبار", value = (decimal?)InventoryMovementCount, unit = "سند گردش · سال جاری", href = "/Warehouse/Lots", tone = "inventory" }
                    }
                },
                new
                {
                    key = "maintenance", title = "نگهداری و تعمیرات", subtitle = "دارایی‌های فنی و دستورکارها",
                    summary = "نمای کلی دارایی‌های تحت نگهداری و دستورکارهای ایجادشده در سال مالی انتخاب‌شده.",
                    metrics = new[]
                    {
                        new { label = "دارایی فنی", value = (decimal?)MaintenanceAssetCount, unit = "دارایی", href = "/Maintenance/Assets", tone = "operations" },
                        new { label = "دستورکار تعمیرات", value = (decimal?)MaintenanceWorkOrderCount, unit = "دستورکار · سال جاری", href = "/Maintenance/WorkOrders", tone = "operations" }
                    }
                },
                new
                {
                    key = "production", title = "تولید و بهره‌وری", subtitle = "سفارش‌ها، BOM و خروجی تولید",
                    summary = "روند تولید، بازده، محصول سالم و ضایعات بر مبنای مقادیر ثبت‌شده تولید.",
                    metrics = new[]
                    {
                        new { label = "سفارش باز", value = (decimal?)ProductionOpenOrders, unit = "سفارش", href = "/Manufacturing/Orders", tone = "operations" },
                        new { label = "در حال تولید", value = (decimal?)ProductionInProgressOrders, unit = "سفارش", href = "/Manufacturing/Orders", tone = "operations" },
                        new { label = "BOM تأییدشده", value = (decimal?)ProductionApprovedBoms, unit = "فرمول ساخت", href = "/Manufacturing", tone = "operations" }
                    }
                },
                new
                {
                    key = "quality", title = "کیفیت و عدم انطباق", subtitle = "شاخص‌های QC و محصول",
                    summary = "شاخص‌های فاقد نتیجه ثبت‌شده حذف می‌شوند؛ نرخ قبولی یا دوباره‌کاری بدون داده QC ساخته نمی‌شود.",
                    metrics = new[]
                    {
                        new { label = "توقف کیفی", value = (decimal?)ProductionQualityHoldOrders, unit = "سفارش", href = "/Manufacturing/Orders", tone = "quality" },
                        new { label = "نرخ قبولی QC", value = (decimal?)null, unit = "نیازمند ثبت نتایج کنترل کیفیت", href = "/Manufacturing", tone = "quality" },
                        new { label = "دوباره‌کاری", value = (decimal?)null, unit = "نیازمند فرم دوباره‌کاری", href = "/Manufacturing", tone = "quality" },
                        new { label = "مرجوعی و شکایت", value = (decimal?)null, unit = "نیازمند اتصال شکایات و مرجوعی", href = "/CRM", tone = "quality" }
                    }
                },
                new
                {
                    key = "sales", title = "فروش و مشتریان",
                    subtitle = TadbirSalesConnected ? "منبع داده متصل · دوره مالی فعال" : "CRM مستقل پورتال · منبع فروش در دسترس نیست",
                    summary = TadbirSalesConnected ? "منبع فروش متصل · فقط خواندنی · جزئیات قرارداد، تسویه و برگشت در دفاتر فروش." : TadbirSalesStatus,
                    metrics = new[]
                    {
                        new { label = "فاکتورهای فروش", value = TadbirSalesConnected ? (decimal?)TadbirInvoiceCount : (decimal?)null, unit = "سند", href = "/Sales/Registers?kind=invoices", tone = "sales" },
                        new { label = "سفارش‌های فروش", value = TadbirSalesConnected ? (decimal?)TadbirSalesOrderCount : (decimal?)null, unit = "سفارش", href = "/Sales/Registers?kind=orders", tone = "sales" },
                        new { label = "مشتریان فعال", value = TadbirSalesConnected ? (decimal?)TadbirCustomerCount : (decimal?)null, unit = "مشتری", href = "/Sales/Registers?kind=customers", tone = "sales" },
                        new { label = "کالا و خدمات", value = TadbirSalesConnected ? (decimal?)TadbirProductCount : (decimal?)null, unit = "قلم", href = "/Sales/Registers?kind=products", tone = "sales" },
                        new { label = "دریافت‌ها", value = TadbirSalesConnected ? (decimal?)TadbirReceiptCount : (decimal?)null, unit = "سند دریافت", href = "/Sales/Registers?kind=receipts", tone = "sales" },
                        new { label = "ارسال‌ها", value = TadbirSalesConnected ? (decimal?)TadbirShipmentCount : (decimal?)null, unit = "سند ارسال", href = "/Sales/Registers?kind=shipments", tone = "sales" },
                        new { label = "فرصت‌های باز CRM", value = (decimal?)OpenOpportunities, unit = "فرصت · پورتال", href = "/CRM/Opportunities", tone = "sales" },
                        new { label = "ارزش وزنی قیف CRM", value = (decimal?)WeightedPipeline, unit = CurrencyCode, href = "/CRM/SalesReport", tone = "sales" }
                    }
                },
                new
                {
                    key = "people", title = "منابع انسانی", subtitle = "وضعیت سرمایه انسانی شرکت",
                    summary = "اطلاعات از پرونده‌های پرسنلی پورتال خوانده می‌شود و وابستگی مستقیم به پایگاه داده سامانه مالی ندارد.",
                    metrics = new[]
                    {
                        new { label = "کل پرونده‌ها", value = (decimal?)TotalPersonnel, unit = "پرسنل", href = "/Personnel", tone = "people" },
                        new { label = "همکاری فعال", value = (decimal?)ActivePersonnel, unit = "پرسنل", href = "/Personnel/Analytics", tone = "people" },
                        new { label = "نیازمند بازبینی", value = (decimal?)PersonnelStatusReview, unit = "پرونده", href = "/Personnel/Analytics", tone = "quality" },
                        new { label = "جذب ۳۰ روز اخیر", value = (decimal?)NewHiresLast30Days, unit = "نفر", href = "/Personnel/Analytics", tone = "people" }
                    }
                },
                new
                {
                    key = "projects", title = "پروژه‌ها و اقدامات", subtitle = "پیشرفت، وظایف و تأخیرها",
                    summary = "وضعیت پروژه‌ها و وظایف فعال شرکت؛ برای مشاهده برنامه و گانت به صفحه پروژه مراجعه کنید.",
                    metrics = new[]
                    {
                        new { label = "پروژه فعال", value = (decimal?)ActiveProjects, unit = "پروژه", href = "/Projects", tone = "operations" },
                        new { label = "وظایف باز", value = (decimal?)OpenTasks, unit = "وظیفه", href = "/Projects/TaskDesk", tone = "operations" },
                        new { label = "وظایف معوق", value = (decimal?)OverdueTasks, unit = "وظیفه", href = "/Projects/TaskDesk", tone = "quality" },
                        new { label = "پیگیری امروز", value = (decimal?)FollowUpsToday, unit = "پیگیری", href = "/CRM/Customers", tone = "sales" },
                        new { label = "پیگیری معوق", value = (decimal?)OverdueFollowUps, unit = "پیگیری", href = "/CRM/Customers", tone = "quality" }
                    }
                },
                new
                {
                    key = "export", title = "صادرات و بازارهای هدف", subtitle = "عملکرد بازار خارجی",
                    summary = "تا ثبت اسناد صادرات، مشتریان خارجی و بازار هدف، هیچ حجم یا حاشیه سودی تخمین زده نمی‌شود.",
                    metrics = new[]
                    {
                        new { label = "حجم صادرات", value = (decimal?)null, unit = "داده صادراتی ثبت نشده", href = "/Sales", tone = "export" },
                        new { label = "حاشیه سود صادرات", value = (decimal?)null, unit = "نیازمند بهای تمام‌شده صادراتی", href = "/Finance/Costing", tone = "export" },
                        new { label = "نرخ تبدیل استعلام", value = (decimal?)null, unit = "نیازمند گردش استعلام صادرات", href = "/CRM/PriceRequests", tone = "export" }
                    }
                },
                new
                {
                    key = "management", title = "پایش و هشدارهای مدیریتی", subtitle = "موارد نیازمند پیگیری",
                    summary = "موارد باز و معوق برای اقدام مدیران؛ برای مشاهده جزئیات روی هر شاخص کلیک کنید.",
                    metrics = new[]
                    {
                        new { label = "درخواست‌های باز", value = (decimal?)OpenRequests, unit = "درخواست", href = "/Requests", tone = "operations" },
                        new { label = "درخواست بحرانی", value = (decimal?)CriticalRequests, unit = "درخواست", href = "/Requests", tone = "quality" },
                        new { label = "درخواست بدون مسئول", value = (decimal?)UnassignedRequests, unit = "درخواست", href = "/Requests", tone = "quality" },
                        new { label = "وظایف معوق", value = (decimal?)OverdueTasks, unit = "وظیفه", href = "/Projects/TaskDesk", tone = "quality" },
                        new { label = "پروژه فعال", value = (decimal?)ActiveProjects, unit = "پروژه", href = "/Projects", tone = "operations" }
                    }
                }
            },
            dataQuality = new
            {
                financeReady = FinanceJournalInfrastructureReady,
                totalJournals = FinanceJournalTotalCount,
                postedJournals = FinancePostedJournalCount,
                unbalancedPostedJournals = FinanceUnbalancedPostedJournalCount,
                salesConnected = TadbirSalesConnected,
                refreshedAt = DataRefreshedAtPersian
            },
            financialTrend = FinancialTrend,
            operationalTrend = OperationalTrend,
            tadbirMonthlySales = TadbirMonthlySales,
            tadbirTopCustomers = TadbirTopCustomers,
            tadbirTopProducts = TadbirTopProducts,
            executiveRatios = financialRatios.Select(x => new
            {
                code = x.Code,
                name = x.Title,
                value = x.Value,
                unit = "%",
                isAvailable = x.Value.HasValue,
                category = "خلاصه مالی",
                interpretation = x.Description,
                formula = x.Formula
            }),
            requestStats = new
            {
                total = TotalRequests,
                open = OpenRequests,
                critical = CriticalRequests,
                unassigned = UnassignedRequests
            },
            managementDecisions = new
            {
                pendingCommercialApprovals = PendingCommercialApprovals,
                pendingFinanceApprovals = PendingFinanceApprovals
            },
            requestStatuses = RequestStatuses,
            recentRequests = RecentRequests,
            productionStatusBreakdown = ProductionStatusBreakdown,
            personnelStatusBreakdown = PersonnelStatusBreakdown,
            projectStats = new
            {
                activeProjects = ActiveProjects,
                openTasks = OpenTasks,
                overdueTasks = OverdueTasks,
                followUpsToday = FollowUpsToday,
                overdueFollowUps = OverdueFollowUps,
                openOpportunities = OpenOpportunities,
                weightedPipeline = WeightedPipeline,
                currencyCode = CurrencyCode
            },
            productionMetrics = new
            {
                openOrders = ProductionOpenOrders,
                inProgressOrders = ProductionInProgressOrders,
                approvedBoms = ProductionApprovedBoms,
                qualityHoldOrders = ProductionQualityHoldOrders,
                goodQuantitySummary = ProductionGoodQuantitySummary,
                scrapQuantitySummary = ProductionScrapQuantitySummary,
                yieldSummary = ProductionYieldSummary
            },
            personnelMetrics = new
            {
                total = TotalPersonnel,
                active = ActivePersonnel,
                former = FormerPersonnel,
                statusReview = PersonnelStatusReview,
                newHiresLast30Days = NewHiresLast30Days
            },
            financeSnapshot = finance is null ? null : new
            {
                totalAssets = finance.TotalAssets,
                totalLiabilities = finance.TotalLiabilities,
                totalEquity = finance.TotalEquity,
                netSales = finance.NetSales,
                costOfGoodsSold = finance.CostOfGoodsSold,
                netProfit = finance.NetProfit
            },
            financialSnapshotStatus = FinancialSnapshotStatus,
            heavyTransactions = new[] { HeavyTransactionToday, HeavyTransactionMonth, HeavyTransactionYear }
                .Where(x => x is not null)
                .Select(x => new
                {
                    id = x!.Id,
                    number = x.Number,
                    amount = x.Amount,
                    postedAtPersian = x.PostedAtPersian,
                    description = x.Description
                })
                .ToArray(),
            heavyTransactionThresholdRial = HeavyTransactionThresholdRial,
            monthComparison = MonthComparison
        };
    }

    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        return new JsonResult(BuildDashboardAnalyticsPayload());
    }

    private async Task LoadTadbirSalesSummaryAsync(CancellationToken ct)
    {
        var configuredPeriod = configuration.GetValue<int?>($"Dashboard:TadbirFiscalPeriods:{FinancialFiscalYear}");
        TadbirFiscalPeriodId = configuredPeriod ?? (FinancialFiscalYear == 1405 ? 21 : 0);
        if (TadbirFiscalPeriodId <= 0)
        {
            TadbirSalesStatus = $"شناسه دوره مالی منبع فروش برای سال {FinancialFiscalYear} تنظیم نشده است.";
            return;
        }

        try
        {
            using var document = await tadbirSales.GetAsync("summary", TadbirFiscalPeriodId, null, 1, 1, ct);
            if (document is null ||
                !document.RootElement.TryGetProperty("source", out var source) ||
                source.GetString() != "live-read-only" ||
                !document.RootElement.TryGetProperty("values", out var values) ||
                values.ValueKind != JsonValueKind.Object)
            {
                TadbirSalesStatus = "اتصال زنده منبع فروش در دسترس نیست؛ شاخص‌های فروش بدون عددسازی خالی می‌مانند.";
                return;
            }

            TadbirCustomerCount = ReadTadbirSummaryCount(values, "CustomerCount");
            TadbirProductCount = ReadTadbirSummaryCount(values, "ProductCount");
            TadbirSalesOrderCount = ReadTadbirSummaryCount(values, "SalesOrderCount");
            TadbirInvoiceCount = ReadTadbirSummaryCount(values, "InvoiceCount");
            TadbirShipmentCount = ReadTadbirSummaryCount(values, "ShipmentCount");
            TadbirSettlementCount = ReadTadbirSummaryCount(values, "SettlementCount");
            TadbirReceiptCount = ReadTadbirSummaryCount(values, "ReceiptCount");
            TadbirContractCount = ReadTadbirSummaryCount(values, "ContractCount");
            TadbirReturnLinkCount = ReadTadbirSummaryCount(values, "ReturnLinkCount");
            TadbirSalesConnected = true;
            TadbirSalesStatus = $"وب‌سرویس زنده تدبیر · دوره مالی {TadbirFiscalPeriodId} · فقط خواندنی";
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            TadbirSalesStatus = "پاسخ منبع فروش در زمان مجاز دریافت نشد.";
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            TadbirSalesStatus = "خواندن خلاصه فروش ناموفق بود؛ اطلاعاتی کپی یا حدس زده نمی‌شود.";
        }
    }

    private async Task LoadTadbirSalesManagementAsync(CancellationToken ct)
    {
        if (!TadbirSalesConnected || TadbirFiscalPeriodId <= 0) return;
        try
        {
            using var document = await tadbirSales.GetAsync(
                "management", TadbirFiscalPeriodId, null, 1, 12, ct, TrendThroughMonth, FinancialFiscalYear);
            if (document is null ||
                !document.RootElement.TryGetProperty("source", out var source) ||
                source.GetString() != "live-read-only")
                return;

            if (document.RootElement.TryGetProperty("monthly", out var monthly) && monthly.ValueKind == JsonValueKind.Array)
            {
                TadbirMonthlySales = monthly.EnumerateArray().Select(row =>
                {
                    var month = ReadJsonInt(row, "month");
                    return new TadbirMonthlySalesRow(
                        month,
                        month is >= 1 and <= 12 ? PersianMonthName(month) : "—",
                        ReadJsonLong(row, "invoiceCount"),
                        ReadJsonDecimal(row, "invoiceTotal"),
                        ReadJsonDecimal(row, "discountTotal"));
                }).Where(x => x.Month is >= 1 and <= 12).OrderBy(x => x.Month).ToArray();
            }

            if (document.RootElement.TryGetProperty("topCustomers", out var customers) && customers.ValueKind == JsonValueKind.Array)
            {
                TadbirTopCustomers = customers.EnumerateArray().Select(row =>
                {
                    var customerId = ReadJsonInt(row, "CustomerId");
                    var sourceName = ReadJsonString(row, "CustomerName");
                    var displayName = LegacyTextQuality.NormalizeOrFallback(sourceName, customerId.ToString());
                    return new TadbirTopCustomerRow(customerId, displayName,
                        ReadJsonLong(row, "InvoiceCount"), ReadJsonDecimal(row, "InvoiceTotal"));
                }).ToArray();
            }

            if (document.RootElement.TryGetProperty("topProducts", out var products) && products.ValueKind == JsonValueKind.Array)
            {
                TadbirTopProducts = products.EnumerateArray().Select(row =>
                {
                    var code = ReadJsonString(row, "Code");
                    var sourceName = ReadJsonString(row, "Name");
                    var displayName = LegacyTextQuality.NormalizeOrFallback(sourceName, code);
                    return new TadbirTopProductRow(code, displayName,
                        ReadJsonDecimal(row, "Quantity"), ReadJsonDecimal(row, "NetSales"));
                }).ToArray();
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Dashboard remains available; the live-only report stays empty on timeout.
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            // Never substitute sample or guessed sales values.
        }
    }

    private static string PersianMonthName(int month) => month switch
    {
        1 => "فروردین", 2 => "اردیبهشت", 3 => "خرداد", 4 => "تیر",
        5 => "مرداد", 6 => "شهریور", 7 => "مهر", 8 => "آبان",
        9 => "آذر", 10 => "دی", 11 => "بهمن", 12 => "اسفند",
        _ => "—"
    };

    private static bool TryGetJsonProperty(JsonElement row, string name, out JsonElement value)
    {
        if (row.TryGetProperty(name, out value)) return true;
        foreach (var property in row.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static int ReadJsonInt(JsonElement row, string name) =>
        TryGetJsonProperty(row, name, out var value) && value.TryGetInt32(out var number) ? number : 0;

    private static long ReadJsonLong(JsonElement row, string name) =>
        TryGetJsonProperty(row, name, out var value) && value.TryGetInt64(out var number) ? Math.Max(0, number) : 0;

    private static decimal ReadJsonDecimal(JsonElement row, string name) =>
        TryGetJsonProperty(row, name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) ? number : 0m;

    private static string ReadJsonString(JsonElement row, string name) =>
        TryGetJsonProperty(row, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static bool IsUnreadableLegacyText(string value) => LegacyTextQuality.IsUnreadable(value);

    private static long ReadTadbirSummaryCount(JsonElement values, string name) =>
        values.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt64(out var count) ? Math.Max(0, count) : 0;

    private async Task LoadHeavyTransactionsAsync(int companyId, DateTime localNow, int offsetMinutes, CancellationToken ct)
    {
        // آستانه از پیکربندی قابل تغییر است؛ هیچ مبلغی در نما به‌صورت ساختگی تولید نمی‌شود.
        HeavyTransactionThresholdRial = Math.Max(0m,
            configuration.GetValue<decimal>("Dashboard:HeavyTransactionThresholdRial", 1_000_000_000m));
        var localDayStart = DateTime.SpecifyKind(localNow.Date.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var localMonthStart = new PersianCalendar().ToDateTime(
            new PersianCalendar().GetYear(localNow), new PersianCalendar().GetMonth(localNow), 1, 0, 0, 0, 0)
            .AddMinutes(offsetMinutes);
        var localYearStart = new PersianCalendar().ToDateTime(
            new PersianCalendar().GetYear(localNow), 1, 1, 0, 0, 0, 0).AddMinutes(offsetMinutes);
        var dayStartUtc = DateTime.SpecifyKind(localDayStart, DateTimeKind.Utc);
        var monthStartUtc = DateTime.SpecifyKind(localMonthStart, DateTimeKind.Utc);
        var yearStartUtc = DateTime.SpecifyKind(localYearStart, DateTimeKind.Utc);
        var tomorrowUtc = dayStartUtc.AddDays(1);
        var nextMonthUtc = DateTime.SpecifyKind(localMonthStart.AddMonths(1), DateTimeKind.Utc);
        var nextYearUtc = DateTime.SpecifyKind(localYearStart.AddYears(1), DateTimeKind.Utc);

        IQueryable<FinanceJournal> posted = db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinanceJournalStatus.Posted
                && x.TotalDebit >= HeavyTransactionThresholdRial && x.PostedAtUtc != null);

        async Task<HeavyTransactionRow?> LatestAsync(DateTime fromUtc, DateTime toUtc)
        {
            var row = await posted.Where(x => x.PostedAtUtc >= fromUtc && x.PostedAtUtc < toUtc)
                .OrderByDescending(x => x.PostedAtUtc).ThenByDescending(x => x.Id)
                .Select(x => new { x.Id, x.Number, x.JournalDate, x.TotalDebit, x.PostedAtUtc, x.Description })
                .FirstOrDefaultAsync(ct);
            return row is null ? null : new HeavyTransactionRow(row.Id, row.Number, row.JournalDate,
                row.TotalDebit, row.PostedAtUtc, FormatPersianDateTime(row.PostedAtUtc!.Value), row.Description);
        }

        HeavyTransactionToday = await LatestAsync(dayStartUtc, tomorrowUtc);
        HeavyTransactionMonth = await LatestAsync(monthStartUtc, nextMonthUtc);
        HeavyTransactionYear = await LatestAsync(yearStartUtc, nextYearUtc);
    }

    private async Task LoadFinancialTrendAsync(int companyId, int fiscalYear, CancellationToken ct)
    {
        var calendar = new PersianCalendar();
        var currentLocal = DateTime.UtcNow.AddMinutes(-(TimeZoneOffsetMinutes ?? 0));
        var lastMonth = fiscalYear == calendar.GetYear(currentLocal) ? calendar.GetMonth(currentLocal) : 12;
        var roles = new[] { FinanceAnalysisRole.NetSales, FinanceAnalysisRole.CostOfGoodsSold, FinanceAnalysisRole.OperatingExpenses };
        var current = await LoadFinancialYearMonthlyRowsAsync(companyId, fiscalYear, roles, ct);
        var previous = fiscalYear > 1399
            ? await LoadFinancialYearMonthlyRowsAsync(companyId, fiscalYear - 1, roles, ct)
            : new Dictionary<int, (decimal Sales, decimal Cogs, decimal Profit)>();
        var rows = new List<MonthlyFinancialTrend>(lastMonth);
        var names = new[] { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
        for (var month = 1; month <= lastMonth; month++)
        {
            var hasCurrent = current.TryGetValue(month, out var now);
            var hasPrevious = previous.TryGetValue(month, out var before);
            rows.Add(new MonthlyFinancialTrend(month, names[month - 1],
                hasCurrent ? now.Sales : null, hasCurrent ? now.Cogs : null, hasCurrent ? now.Profit : null,
                hasPrevious ? before.Sales : null, hasPrevious ? before.Cogs : null, hasPrevious ? before.Profit : null));
        }
        FinancialTrend = rows;
    }

    private async Task<Dictionary<int, (decimal Sales, decimal Cogs, decimal Profit)>> LoadFinancialYearMonthlyRowsAsync(
        int companyId, int fiscalYear, FinanceAnalysisRole[] roles, CancellationToken ct)
    {
        var calendar = new PersianCalendar();
        var fromDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear, 1, 1, 0, 0, 0, 0));
        var toDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));
        var mappings = await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && roles.Contains(x.Role)
                && x.EffectiveFrom <= toDate && (x.EffectiveTo == null || x.EffectiveTo >= fromDate))
            .OrderBy(x => x.AccountId).ThenByDescending(x => x.EffectiveFrom).ToListAsync(ct);
        var activeMappings = mappings.GroupBy(x => new { x.AccountId, x.Role })
            .Select(g => g.OrderByDescending(x => x.EffectiveFrom).First()).ToList();
        var rolesByAccount = activeMappings.GroupBy(x => x.AccountId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Role).Distinct().ToArray());
        if (rolesByAccount.Count == 0) return [];        var mappedAccountQuery = db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && roles.Contains(x.Role)
                && x.EffectiveFrom <= toDate && (x.EffectiveTo == null || x.EffectiveTo >= fromDate))
            .Select(x => x.AccountId);
        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && mappedAccountQuery.Any(accountId => accountId == x.Id))
            .Select(x => new { x.Id, x.Nature }).ToDictionaryAsync(x => x.Id, x => x.Nature, ct);
        var closingIds = (from line in db.FinanceJournalLines.AsNoTracking()
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId } equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && account.CompanyId == companyId
                && account.AccountType == FinanceAccountType.Memorandum && (account.Code == "712" || account.Code == "713")
            select line.JournalId).Distinct();
        var openingIds = (from line in db.FinanceJournalLines.AsNoTracking()
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId } equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && account.CompanyId == companyId
                && account.AccountType == FinanceAccountType.Memorandum && account.Code == "711"
            select line.JournalId).Distinct();
        var monthlyRows = await (from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= fromDate && journal.JournalDate <= toDate
                && mappedAccountQuery.Any(accountId => accountId == line.AccountId) && !closingIds.Contains(journal.Id) && !openingIds.Contains(journal.Id)
            group line by new { journal.JournalDate, line.AccountId } into grouped
            select new { grouped.Key.JournalDate, grouped.Key.AccountId, Debit = grouped.Sum(x => x.Debit), Credit = grouped.Sum(x => x.Credit) })
            .ToListAsync(ct);
        var calendarMonthRows = monthlyRows.Select(x => new
        {
            Month = calendar.GetMonth(x.JournalDate.ToDateTime(TimeOnly.MinValue)),
            x.AccountId, x.Debit, x.Credit
        }).ToList();
        var result = new Dictionary<int, (decimal Sales, decimal Cogs, decimal Profit)>();
        foreach (var monthRows in calendarMonthRows.GroupBy(x => x.Month))
        {
            decimal sales = 0m, cogs = 0m, expenses = 0m;
            foreach (var item in monthRows)
            {
                if (!accounts.TryGetValue(item.AccountId, out var nature) ||
                    !rolesByAccount.TryGetValue(item.AccountId, out var mappedRoles)) continue;
                var signed = nature == FinanceAccountNature.Debit ? item.Debit - item.Credit : item.Credit - item.Debit;
                foreach (var role in mappedRoles)
                {
                    if (role == FinanceAnalysisRole.NetSales) sales += signed;
                    else if (role == FinanceAnalysisRole.CostOfGoodsSold) cogs += signed;
                    else if (role == FinanceAnalysisRole.OperatingExpenses) expenses += signed;
                }
            }
            result[monthRows.Key] = (sales, cogs, sales - cogs - expenses);
        }
        return result;
    }

    private async Task LoadOperationalTrendAsync(int companyId, int selectedYear, int currentYear, int currentMonth, int offsetMinutes, CancellationToken ct)
    {
        var calendar = new PersianCalendar();
        TrendThroughMonth = selectedYear == currentYear ? currentMonth : 12;
        var startCurrent = calendar.ToDateTime(selectedYear, 1, 1, 0, 0, 0, 0);
        var endCurrent = calendar.ToDateTime(selectedYear, TrendThroughMonth, calendar.GetDaysInMonth(selectedYear, TrendThroughMonth), 23, 59, 59, 999);
        var startPrevious = calendar.ToDateTime(selectedYear - 1, 1, 1, 0, 0, 0, 0);
        var startUtc = DateTime.SpecifyKind(startPrevious.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(endCurrent.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var productionDates = await db.ProductionOrders.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.CreatedAtUtc >= startUtc && x.CreatedAtUtc <= endUtc)
            .Select(x => x.CreatedAtUtc).ToListAsync(ct);
        var purchaseDates = await db.PurchaseOrders.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.CreatedAtUtc >= startUtc && x.CreatedAtUtc <= endUtc)
            .Select(x => x.CreatedAtUtc).ToListAsync(ct);
        var salesDates = await db.CrmQuotations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IssueDateUtc >= startUtc && x.IssueDateUtc <= endUtc)
            .Select(x => x.IssueDateUtc).ToListAsync(ct);
        var requestDates = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.CreatedAt >= startUtc && x.CreatedAt <= endUtc)
            .Select(x => x.CreatedAt).ToListAsync(ct);
        int JalaliMonth(DateTime value) => calendar.GetMonth(value);
        int JalaliYear(DateTime value) => calendar.GetYear(value);
        var labels = new[] { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
        var production = productionDates.ToArray();
        var purchases = purchaseDates.ToArray();
        var sales = salesDates.ToArray();
        var requests = requestDates.ToArray();
        var result = new List<OperationalMonthlyTrend>();
        for (var month = 1; month <= TrendThroughMonth; month++)
        {
            int Count(DateTime[] values, int year) => values.Count(x => JalaliYear(x) == year && JalaliMonth(x) == month);
            result.Add(new OperationalMonthlyTrend(month, labels[month - 1],
                Count(production, selectedYear), Count(production, selectedYear - 1),
                Count(purchases, selectedYear), Count(purchases, selectedYear - 1),
                Count(sales, selectedYear), Count(sales, selectedYear - 1),
                Count(requests, selectedYear), Count(requests, selectedYear - 1)));
        }
        OperationalTrend = result;
        var previousMonth = TrendThroughMonth == 1 ? 12 : TrendThroughMonth - 1;
        var previousMonthYear = TrendThroughMonth == 1 ? selectedYear - 1 : selectedYear;
        int CurrentCount(DateTime[] values) => values.Count(x => JalaliYear(x) == selectedYear && JalaliMonth(x) == TrendThroughMonth);
        int PreviousCount(DateTime[] values) => values.Count(x => JalaliYear(x) == previousMonthYear && JalaliMonth(x) == previousMonth);
        var labelsForComparison = new[] { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
        MonthComparison = new MonthlyComparison(labelsForComparison[TrendThroughMonth - 1], labelsForComparison[previousMonth - 1],
            CurrentCount(production), PreviousCount(production),
            CurrentCount(purchases), PreviousCount(purchases),
            CurrentCount(sales), PreviousCount(sales),
            CurrentCount(requests), PreviousCount(requests));
    }

    private static string DashboardExcelRoot(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "ManagementDashboard", companyId.ToString(CultureInfo.InvariantCulture));

    private async Task LoadLatestDashboardImportAsync(int companyId, CancellationToken cancellationToken)
    {
        LatestDashboardImport = null;
        var root = DashboardExcelRoot(companyId);
        if (!Directory.Exists(root)) return;
        var records = new List<DashboardExcelImport>();
        foreach (var path in Directory.GetFiles(root, "*.dashboard.json", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var record = JsonSerializer.Deserialize<DashboardExcelImport>(
                    await System.IO.File.ReadAllTextAsync(path, cancellationToken), DashboardExcelJsonOptions);
                if (record is not null && Guid.TryParseExact(record.Id, "N", out _) &&
                    System.IO.File.Exists(Path.Combine(root, record.Id + ".xlsx")))
                    records.Add(record);
            }
            catch (JsonException) { }
        }
        LatestDashboardImport = records.OrderByDescending(x => x.UploadedAtUtc).FirstOrDefault();
    }

    public async Task<IActionResult> OnGetDownloadExcelTemplateAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        return File(ManagementDashboardExcelService.CreateTemplate(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Management-Dashboard-Template.xlsx");
    }

    public async Task<IActionResult> OnPostUploadExcelAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        var file = DashboardExcelFile;
        if (file is null || file.Length == 0)
        {
            DashboardExcelError = "فایل Excel را انتخاب کنید.";
            return Page();
        }
        if (file.Length > MaxDashboardExcelBytes)
        {
            DashboardExcelError = "حداکثر حجم فایل Excel ده مگابایت است.";
            return Page();
        }
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            DashboardExcelError = "فقط فایل استاندارد .xlsx پذیرفته می‌شود.";
            return Page();
        }

        await using (var signatureStream = file.OpenReadStream())
        {
            var signature = new byte[2];
            if (await signatureStream.ReadAsync(signature, cancellationToken) != 2 ||
                signature[0] != 0x50 || signature[1] != 0x4B)
            {
                DashboardExcelError = "ساختار فایل XLSX معتبر نیست.";
                return Page();
            }
        }

        IReadOnlyList<ManagementDashboardMetric> metrics;
        try
        {
            await using var input = file.OpenReadStream();
            metrics = ManagementDashboardExcelService.Read(input);
        }
        catch (InvalidDataException ex)
        {
            DashboardExcelError = ex.Message;
            return Page();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            DashboardExcelError = "خواندن فایل Excel ناموفق بود؛ قالب نمونه را دریافت و دوباره تکمیل کنید.";
            return Page();
        }

        var root = DashboardExcelRoot(companyId);
        Directory.CreateDirectory(root);
        var id = Guid.NewGuid().ToString("N");
        var workbookPath = Path.Combine(root, id + ".xlsx");
        var metadataPath = Path.Combine(root, id + ".dashboard.json");
        try
        {
            await using (var output = new FileStream(workbookPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 81920, FileOptions.Asynchronous))
                await file.CopyToAsync(output, cancellationToken);

            await using var hashStream = System.IO.File.OpenRead(workbookPath);
            var sha = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, cancellationToken));
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name ?? "unknown";
            var originalName = Path.GetFileName(file.FileName);
            if (originalName.Length > 180) originalName = originalName[..180];
            var record = new DashboardExcelImport(id, originalName, file.Length, DateTime.UtcNow,
                sha, userId, metrics);
            await System.IO.File.WriteAllTextAsync(metadataPath,
                JsonSerializer.Serialize(record, DashboardExcelJsonOptions), cancellationToken);
            LatestDashboardImport = record;
            DashboardExcelNotice = $"فایل با موفقیت اعتبارسنجی و ثبت شد؛ {metrics.Count:N0} شاخص تکمیلی بارگذاری شد.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            foreach (var item in new[] { workbookPath, metadataPath })
                if (System.IO.File.Exists(item)) System.IO.File.Delete(item);
            DashboardExcelError = "ذخیره فایل انجام نشد؛ داده‌های زنده پایگاه داده بدون تغییر باقی ماند.";
        }

        return Page();
    }

    public async Task<IActionResult> OnGetDownloadExcelAsync(string id, CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;
        if (db.CurrentCompanyId is not int companyId || companyId <= 0 ||
            !Guid.TryParseExact(id, "N", out _)) return NotFound();

        var path = Path.Combine(DashboardExcelRoot(companyId), id + ".xlsx");
        if (!System.IO.File.Exists(path)) return NotFound();
        var record = LatestDashboardImport?.Id == id ? LatestDashboardImport : null;
        var name = record?.OriginalFileName ?? "Management-Dashboard.xlsx";
        return PhysicalFile(path,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        // Reuse the exact same company-membership authorization and tenant-scoped queries
        // as the on-screen report; never create a broader export-only data path.
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;

        using var workbook = new XLWorkbook();
        var summary = workbook.Worksheets.Add("شاخص‌های مدیریتی");
        summary.Cell(1, 1).Value = "شاخص";
        summary.Cell(1, 2).Value = "مقدار";
        var metrics = new (string Name, string Value, decimal? Numeric)[]
        {
            ("سال مالی داشبورد", FinancialFiscalYear.ToString(System.Globalization.CultureInfo.InvariantCulture), FinancialFiscalYear),
            ("وضعیت محاسبه مالی", FinancialSnapshotStatus, null),
            ("جمع دارایی‌ها", FinancialSnapshot?.TotalAssets.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.TotalAssets),
            ("جمع بدهی‌ها", FinancialSnapshot?.TotalLiabilities.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.TotalLiabilities),
            ("حقوق مالکانه", FinancialSnapshot?.TotalEquity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.TotalEquity),
            ("فروش خالص", FinancialSnapshot?.NetSales.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.NetSales),
            ("بهای تمام‌شده کالای فروش‌رفته", FinancialSnapshot?.CostOfGoodsSold.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.CostOfGoodsSold),
            ("سود خالص", FinancialSnapshot?.NetProfit.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "داده موجود نیست", FinancialSnapshot?.NetProfit),
            ("کل درخواست‌ها", TotalRequests.ToString(System.Globalization.CultureInfo.InvariantCulture), TotalRequests),
            ("درخواست‌های باز", OpenRequests.ToString(System.Globalization.CultureInfo.InvariantCulture), OpenRequests),
            ("درخواست‌های فوری", CriticalRequests.ToString(System.Globalization.CultureInfo.InvariantCulture), CriticalRequests),
            ("درخواست‌های بدون مسئول", UnassignedRequests.ToString(System.Globalization.CultureInfo.InvariantCulture), UnassignedRequests),
            ("سفارش‌های باز تولید", ProductionOpenOrders.ToString(System.Globalization.CultureInfo.InvariantCulture), ProductionOpenOrders),
            ("سفارش‌های در حال اجرا", ProductionInProgressOrders.ToString(System.Globalization.CultureInfo.InvariantCulture), ProductionInProgressOrders),
            ("سفارش‌های توقف کیفی", ProductionQualityHoldOrders.ToString(System.Globalization.CultureInfo.InvariantCulture), ProductionQualityHoldOrders),
            ("محصول سالم به تفکیک واحد", ProductionGoodQuantitySummary, null),
            ("ضایعات به تفکیک واحد", ProductionScrapQuantitySummary, null),
            ("بازده تولید به تفکیک واحد", ProductionYieldSummary, null),
            ("BOM تأییدشده", ProductionApprovedBoms.ToString(System.Globalization.CultureInfo.InvariantCulture), ProductionApprovedBoms),
            ("پروژه‌های فعال", ActiveProjects.ToString(System.Globalization.CultureInfo.InvariantCulture), ActiveProjects),
            ("وظایف باز", OpenTasks.ToString(System.Globalization.CultureInfo.InvariantCulture), OpenTasks),
            ("وظایف عقب‌افتاده", OverdueTasks.ToString(System.Globalization.CultureInfo.InvariantCulture), OverdueTasks),
            ("پیگیری‌های معوق", OverdueFollowUps.ToString(System.Globalization.CultureInfo.InvariantCulture), OverdueFollowUps),
            ("پیگیری‌های امروز", FollowUpsToday.ToString(System.Globalization.CultureInfo.InvariantCulture), FollowUpsToday),
            ("فرصت‌های فروش باز", OpenOpportunities.ToString(System.Globalization.CultureInfo.InvariantCulture), OpenOpportunities),
            ("ارزش وزنی قیف فروش", WeightedPipeline.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), WeightedPipeline),
            ("واحد پول قیف", CurrencyCode, null),
            ("کل کارکنان", TotalPersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture), TotalPersonnel),
            ("کارکنان فعال", ActivePersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture), ActivePersonnel),
            ("خاتمه همکاری", FormerPersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture), FormerPersonnel),
            ("نیازمند تأیید وضعیت همکاری", PersonnelStatusReview.ToString(System.Globalization.CultureInfo.InvariantCulture), PersonnelStatusReview),
            ("استخدام در ۳۰ روز اخیر", NewHiresLast30Days.ToString(System.Globalization.CultureInfo.InvariantCulture), NewHiresLast30Days)
        };
        for (var i = 0; i < metrics.Length; i++)
        {
            summary.Cell(i + 2, 1).Value = metrics[i].Name;
            if (metrics[i].Numeric is decimal numeric)
            {
                summary.Cell(i + 2, 2).Value = numeric;
                summary.Cell(i + 2, 2).Style.NumberFormat.Format = "#,##0.##";
            }
            else
            {
                summary.Cell(i + 2, 2).Value = metrics[i].Value;
            }
        }
        summary.Cell(metrics.Length + 3, 1).Value = "\u0632\u0645\u0627\u0646 \u062a\u0647\u06cc\u0647 \u06af\u0632\u0627\u0631\u0634";
        summary.Cell(metrics.Length + 3, 2).Value = PersianDateFormatter.Format(PersianFiscalCalendar.TehranNow(DateTime.UtcNow), includeTime: true);
        summary.Range(1, 1, 1, 2).Style.Font.Bold = true;
        summary.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        summary.SheetView.FreezeRows(1);
        summary.Columns().AdjustToContents(1, 60);

        AddBreakdownSheet(workbook, "وضعیت درخواست‌ها", "وضعیت", RequestStatuses.Select(x => (x.Status, x.Count)));
        AddBreakdownSheet(workbook, "اولویت درخواست‌ها", "اولویت", RequestPriorities.Select(x => (x.Priority, x.Count)));
        AddBreakdownSheet(workbook, "وضعیت سفارش تولید", "وضعیت", ProductionStatusBreakdown.Select(x => (x.Label, x.Count)));
        AddBreakdownSheet(workbook, "\u0648\u0627\u062d\u062f\u0647\u0627\u06cc \u0633\u0627\u0632\u0645\u0627\u0646\u06cc", "\u0648\u0627\u062d\u062f", DepartmentBreakdown.Select(x => (x.Department, x.Count)));

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return File(output.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Saba-Company-Operations-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

    private static string FormatPersianDateTime(DateTime utc)
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.Utc; }
        catch (InvalidTimeZoneException) { zone = TimeZoneInfo.Utc; }
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
        var calendar = new PersianCalendar();
        var culture = CultureInfo.GetCultureInfo("fa-IR");
        return $"{calendar.GetYear(local).ToString("0000", culture)}/{calendar.GetMonth(local).ToString("00", culture)}/{calendar.GetDayOfMonth(local).ToString("00", culture)} {local.ToString("HH:mm", culture)}";
    }

    private static string ProductionStatusLabel(ProductionOrderStatus status) => status switch
    {
        ProductionOrderStatus.Planned => "برنامه‌ریزی‌شده",
        ProductionOrderStatus.Released => "آزادشده",
        ProductionOrderStatus.InProgress => "در حال تولید",
        ProductionOrderStatus.QualityHold => "توقف کیفی",
        ProductionOrderStatus.Completed => "تکمیل‌شده",
        ProductionOrderStatus.Cancelled => "لغوشده",
        _ => status.ToString()
    };
    private static void AddBreakdownSheet(XLWorkbook workbook, string sheetName, string firstColumn,
        IEnumerable<(string Label, int Count)> rows)
    {
        var sheet = workbook.Worksheets.Add(sheetName);
        sheet.Cell(1, 1).Value = firstColumn;
        sheet.Cell(1, 2).Value = "تعداد";
        var index = 2;
        foreach (var row in rows)
        {
            sheet.Cell(index, 1).Value = row.Label;
            sheet.Cell(index, 2).Value = row.Count;
            index++;
        }
        sheet.Range(1, 1, 1, 2).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, 60);
    }

}
