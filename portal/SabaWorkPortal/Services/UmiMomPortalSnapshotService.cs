using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public sealed class UmiMomPortalSnapshotService
{
    private const int RowLimit = 2000;

    public async Task<object> BuildAsync(PortalDbContext db, int companyId, CancellationToken cancellationToken)
    {
        var tables = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["بازار.مشتریان"] = await ReadTenantRows(db.CrmCustomers, companyId, cancellationToken),
            ["بازار.فرصت‌های_فروش"] = await ReadTenantRows(db.CrmOpportunities, companyId, cancellationToken),
            ["بازار.فعالیت‌های_مشتری"] = await ReadTenantRows(db.CrmActivities, companyId, cancellationToken),
            ["فروش.پیش‌فاکتورها"] = await ReadTenantRows(db.CrmQuotations, companyId, cancellationToken),
            ["فروش.اقلام_پیش‌فاکتور"] = await ReadTenantRows(db.CrmQuotationLines, companyId, cancellationToken),
            ["فروش.سفارش‌ها"] = await ReadTenantRows(db.SalesOrders, companyId, cancellationToken),
            ["فروش.اقلام_سفارش"] = await ReadTenantRows(db.SalesOrderLines, companyId, cancellationToken),
            ["انبار.کالاها"] = await ReadTenantRows(db.InventoryItems, companyId, cancellationToken),
            ["انبار.مکان‌ها"] = await ReadTenantRows(db.WarehouseLocations, companyId, cancellationToken),
            ["انبار.بچ‌ها"] = await ReadTenantRows(db.InventoryLots, companyId, cancellationToken),
            ["انبار.گردش_کالا"] = await ReadTenantRows(db.InventoryMovements, companyId, cancellationToken),
            ["تأمین.تأمین‌کنندگان"] = await ReadTenantRows(db.ProcurementSuppliers, companyId, cancellationToken),
            ["تأمین.درخواست‌های_خرید"] = await ReadTenantRows(db.PurchaseRequests, companyId, cancellationToken),
            ["تأمین.اقلام_درخواست_خرید"] = await ReadTenantRows(db.PurchaseRequestLines, companyId, cancellationToken),
            ["تأمین.سفارش‌های_خرید"] = await ReadTenantRows(db.PurchaseOrders, companyId, cancellationToken),
            ["تأمین.اقلام_سفارش_خرید"] = await ReadTenantRows(db.PurchaseOrderLines, companyId, cancellationToken),
            ["تأمین.رسیدهای_کالا"] = await ReadTenantRows(db.ProcurementGoodsReceipts, companyId, cancellationToken),
            ["تأمین.اقلام_رسید_کالا"] = await ReadTenantRows(db.ProcurementGoodsReceiptLines, companyId, cancellationToken),
            ["تولید.ساختار_مواد"] = await ReadTenantRows(db.ManufacturingBoms, companyId, cancellationToken),
            ["تولید.اقلام_ساختار_مواد"] = await ReadTenantRows(db.ManufacturingBomLines, companyId, cancellationToken),
            ["تولید.دستورهای_تولید"] = await ReadTenantRows(db.ProductionOrders, companyId, cancellationToken),
            ["تولید.مصرف_مواد"] = await ReadTenantRows(db.ProductionMaterialIssues, companyId, cancellationToken),
            ["تولید.رزرو_مواد"] = await ReadTenantRows(db.ProductionMaterialReservations, companyId, cancellationToken),
            ["تولید.عملیات_ثبت‌شده"] = await ReadTenantRows(db.ProductionOperationEntries, companyId, cancellationToken),
            ["تولید.خروجی_تولید"] = await ReadTenantRows(db.ProductionOutputs, companyId, cancellationToken),
            ["تولید.هزینه‌های_واقعی"] = await ReadTenantRows(db.ProductionCostEntries, companyId, cancellationToken),
            ["تولید.تصاویر_بهای_تمام‌شده"] = await ReadTenantRows(db.ProductionCostingSnapshots, companyId, cancellationToken),
            ["تولید.اقلام_بهای_تمام‌شده"] = await ReadTenantRows(db.ProductionCostingSnapshotLines, companyId, cancellationToken),
            ["برنامه‌ریزی.تقاضای_تولید"] = await ReadTenantRows(db.ProductionDemands, companyId, cancellationToken),
            ["برنامه‌ریزی.اجرای_برنامه"] = await ReadTenantRows(db.ProductionPlanningRuns, companyId, cancellationToken),
            ["برنامه‌ریزی.اقلام_برنامه"] = await ReadTenantRows(db.ProductionPlanningLines, companyId, cancellationToken),
            ["برنامه‌ریزی.نیاز_مواد"] = await ReadTenantRows(db.ProductionMaterialRequirements, companyId, cancellationToken),
            ["برنامه‌ریزی.مراکز_کاری"] = await ReadTenantRows(db.ProductionWorkCenters, companyId, cancellationToken),
            ["برنامه‌ریزی.مسیر_عملیات"] = await ReadTenantRows(db.ProductionRoutingOperations, companyId, cancellationToken),
            ["برنامه‌ریزی.بار_ظرفیت"] = await ReadTenantRows(db.ProductionCapacityLoads, companyId, cancellationToken),
            ["برنامه‌ریزی.تقویم_کاری"] = await ReadTenantRows(db.ProductionPlanningCalendarDays, companyId, cancellationToken),
            ["نگهداری.دارایی‌ها"] = await ReadTenantRows(db.MaintenanceAssets, companyId, cancellationToken),
            ["نگهداری.برنامه‌های_پیشگیرانه"] = await ReadTenantRows(db.MaintenancePlans, companyId, cancellationToken),
            ["نگهداری.دستورکارها"] = await ReadTenantRows(db.MaintenanceWorkOrders, companyId, cancellationToken),
            ["نگهداری.قطعات_مصرفی"] = await ReadTenantRows(db.MaintenanceWorkOrderParts, companyId, cancellationToken),
            ["نگهداری.کارکرد_تعمیرات"] = await ReadTenantRows(db.MaintenanceWorkOrderLaborEntries, companyId, cancellationToken),
            ["نگهداری.رویدادهای_توقف"] = await ReadTenantRows(db.MaintenanceDowntimeEvents, companyId, cancellationToken),
            ["نگهداری.شاخص‌های_قابلیت_اطمینان"] = await ReadTenantRows(db.MaintenanceKpiDefinitions, companyId, cancellationToken),
            ["نگهداری.تحلیل_علت_ریشه‌ای"] = await ReadTenantRows(db.MaintenanceRootCauseAnalyses, companyId, cancellationToken),
            ["نگهداری.اقدامات_اصلاحی"] = await ReadTenantRows(db.MaintenanceCapaActions, companyId, cancellationToken),
            ["نگهداری.تأیید_بازگشت_به_سرویس"] = await ReadTenantRows(db.MaintenanceReturnToServices, companyId, cancellationToken),
            ["مالی.دوره‌های_مالی"] = await ReadTenantRows(db.FinanceFiscalPeriods, companyId, cancellationToken),
            ["مالی.حساب‌ها"] = await ReadTenantRows(db.FinanceAccounts, companyId, cancellationToken),
            ["مالی.حساب‌های_تفصیلی"] = await ReadTenantRows(db.FinanceDetailAccounts, companyId, cancellationToken),
            ["مالی.مراکز_هزینه"] = await ReadTenantRows(db.FinanceCostCenters, companyId, cancellationToken),
            ["مالی.اسناد_حسابداری"] = await ReadTenantRows(db.FinanceJournals, companyId, cancellationToken),
            ["مالی.اقلام_اسناد_حسابداری"] = await ReadTenantRows(db.FinanceJournalLines, companyId, cancellationToken),
            ["مالی.بودجه‌ها"] = await ReadTenantRows(db.FinanceBudgets, companyId, cancellationToken),
            ["مالی.اقلام_بودجه"] = await ReadTenantRows(db.FinanceBudgetLines, companyId, cancellationToken),
            ["مالی.دارایی‌های_ثابت"] = await ReadTenantRows(db.FinanceFixedAssets, companyId, cancellationToken),
            ["مالی.نرخ‌های_ارز"] = await ReadTenantRows(db.FinanceExchangeRates, companyId, cancellationToken),
            ["مالی.تراکنش‌های_صندوق"] = await ReadTenantRows(db.FinanceCashTransactions, companyId, cancellationToken),
            ["مالی.نرخ‌های_هزینه_ساخت"] = await ReadTenantRows(db.ManufacturingCostRates, companyId, cancellationToken),
            ["مالی.سیاست‌های_هزینه‌یابی"] = await ReadTenantRows(db.CompanyCostingPolicies, companyId, cancellationToken),
            ["پروژه.پروژه‌ها"] = await ReadTenantRows(db.Projects, companyId, cancellationToken),
            ["پروژه.فعالیت‌ها"] = await ReadTenantRows(db.ProjectTasks, companyId, cancellationToken),
            ["پروژه.مراحل"] = await ReadTenantRows(db.ProjectPhases, companyId, cancellationToken),
            ["پروژه.نقاط_عطف"] = await ReadTenantRows(db.ProjectMilestones, companyId, cancellationToken),
            ["پروژه.ریسک‌ها"] = await ReadTenantRows(db.ProjectRisks, companyId, cancellationToken),
            ["پروژه.گزارش‌های_پیشرفت"] = await ReadTenantRows(db.ProjectProgressReports, companyId, cancellationToken)
        };

        var json = JsonSerializer.Serialize(tables);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        var counts = tables.ToDictionary(
            item => item.Key,
            item => (int)item.Value.GetType().GetProperty("Count")!.GetValue(item.Value)!,
            StringComparer.Ordinal);

        var truncatedTables = tables.Values.Count(value =>
            (bool)value.GetType().GetProperty("Truncated")!.GetValue(value)!);

        return new
        {
            source = "SabaWorkPortal",
            companyId,
            generatedAtUtc = DateTimeOffset.UtcNow,
            snapshotHash = hash,
            snapshotHashScope = "first-page-per-table-plus-total-counts",
            readOnly = true,
            rowLimitPerTable = RowLimit,
            tableCount = tables.Count,
            totalRows = counts.Values.Sum(),
            truncatedTables,
            counts,
            tables
        };
    }

    public async Task<object> ReadTablePageAsync(
        PortalDbContext db,
        int companyId,
        string tableKey,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page must be positive and page size must be between 1 and 500.");

        return tableKey switch
        {
            "بازار.مشتریان" => await ReadTenantPage(db.CrmCustomers, companyId, tableKey, page, pageSize, cancellationToken),
            "بازار.فرصت‌های_فروش" => await ReadTenantPage(db.CrmOpportunities, companyId, tableKey, page, pageSize, cancellationToken),
            "بازار.فعالیت‌های_مشتری" => await ReadTenantPage(db.CrmActivities, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.پیش‌فاکتورها" => await ReadTenantPage(db.CrmQuotations, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.اقلام_پیش‌فاکتور" => await ReadTenantPage(db.CrmQuotationLines, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.سفارش‌ها" => await ReadTenantPage(db.SalesOrders, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.اقلام_سفارش" => await ReadTenantPage(db.SalesOrderLines, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.کالاها" => await ReadTenantPage(db.InventoryItems, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.مکان‌ها" => await ReadTenantPage(db.WarehouseLocations, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.بچ‌ها" => await ReadTenantPage(db.InventoryLots, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.گردش_کالا" => await ReadTenantPage(db.InventoryMovements, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.تأمین‌کنندگان" => await ReadTenantPage(db.ProcurementSuppliers, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.درخواست‌های_خرید" => await ReadTenantPage(db.PurchaseRequests, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_درخواست_خرید" => await ReadTenantPage(db.PurchaseRequestLines, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.سفارش‌های_خرید" => await ReadTenantPage(db.PurchaseOrders, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_سفارش_خرید" => await ReadTenantPage(db.PurchaseOrderLines, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.رسیدهای_کالا" => await ReadTenantPage(db.ProcurementGoodsReceipts, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_رسید_کالا" => await ReadTenantPage(db.ProcurementGoodsReceiptLines, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.ساختار_مواد" => await ReadTenantPage(db.ManufacturingBoms, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.اقلام_ساختار_مواد" => await ReadTenantPage(db.ManufacturingBomLines, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.دستورهای_تولید" => await ReadTenantPage(db.ProductionOrders, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.مصرف_مواد" => await ReadTenantPage(db.ProductionMaterialIssues, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.رزرو_مواد" => await ReadTenantPage(db.ProductionMaterialReservations, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.عملیات_ثبت‌شده" => await ReadTenantPage(db.ProductionOperationEntries, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.خروجی_تولید" => await ReadTenantPage(db.ProductionOutputs, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.هزینه‌های_واقعی" => await ReadTenantPage(db.ProductionCostEntries, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.تصاویر_بهای_تمام‌شده" => await ReadTenantPage(db.ProductionCostingSnapshots, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.اقلام_بهای_تمام‌شده" => await ReadTenantPage(db.ProductionCostingSnapshotLines, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.تقاضای_تولید" => await ReadTenantPage(db.ProductionDemands, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.اجرای_برنامه" => await ReadTenantPage(db.ProductionPlanningRuns, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.اقلام_برنامه" => await ReadTenantPage(db.ProductionPlanningLines, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.نیاز_مواد" => await ReadTenantPage(db.ProductionMaterialRequirements, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.مراکز_کاری" => await ReadTenantPage(db.ProductionWorkCenters, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.مسیر_عملیات" => await ReadTenantPage(db.ProductionRoutingOperations, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.بار_ظرفیت" => await ReadTenantPage(db.ProductionCapacityLoads, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.تقویم_کاری" => await ReadTenantPage(db.ProductionPlanningCalendarDays, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.دارایی‌ها" => await ReadTenantPage(db.MaintenanceAssets, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.برنامه‌های_پیشگیرانه" => await ReadTenantPage(db.MaintenancePlans, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.دستورکارها" => await ReadTenantPage(db.MaintenanceWorkOrders, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.قطعات_مصرفی" => await ReadTenantPage(db.MaintenanceWorkOrderParts, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.کارکرد_تعمیرات" => await ReadTenantPage(db.MaintenanceWorkOrderLaborEntries, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.رویدادهای_توقف" => await ReadTenantPage(db.MaintenanceDowntimeEvents, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.شاخص‌های_قابلیت_اطمینان" => await ReadTenantPage(db.MaintenanceKpiDefinitions, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.تحلیل_علت_ریشه‌ای" => await ReadTenantPage(db.MaintenanceRootCauseAnalyses, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.اقدامات_اصلاحی" => await ReadTenantPage(db.MaintenanceCapaActions, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.تأیید_بازگشت_به_سرویس" => await ReadTenantPage(db.MaintenanceReturnToServices, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.دوره‌های_مالی" => await ReadTenantPage(db.FinanceFiscalPeriods, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.حساب‌ها" => await ReadTenantPage(db.FinanceAccounts, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.حساب‌های_تفصیلی" => await ReadTenantPage(db.FinanceDetailAccounts, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.مراکز_هزینه" => await ReadTenantPage(db.FinanceCostCenters, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اسناد_حسابداری" => await ReadTenantPage(db.FinanceJournals, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اقلام_اسناد_حسابداری" => await ReadTenantPage(db.FinanceJournalLines, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.بودجه‌ها" => await ReadTenantPage(db.FinanceBudgets, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اقلام_بودجه" => await ReadTenantPage(db.FinanceBudgetLines, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.دارایی‌های_ثابت" => await ReadTenantPage(db.FinanceFixedAssets, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.نرخ‌های_ارز" => await ReadTenantPage(db.FinanceExchangeRates, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.تراکنش‌های_صندوق" => await ReadTenantPage(db.FinanceCashTransactions, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.نرخ‌های_هزینه_ساخت" => await ReadTenantPage(db.ManufacturingCostRates, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.سیاست‌های_هزینه‌یابی" => await ReadTenantPage(db.CompanyCostingPolicies, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.پروژه‌ها" => await ReadTenantPage(db.Projects, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.فعالیت‌ها" => await ReadTenantPage(db.ProjectTasks, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.مراحل" => await ReadTenantPage(db.ProjectPhases, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.نقاط_عطف" => await ReadTenantPage(db.ProjectMilestones, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.ریسک‌ها" => await ReadTenantPage(db.ProjectRisks, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.گزارش‌های_پیشرفت" => await ReadTenantPage(db.ProjectProgressReports, companyId, tableKey, page, pageSize, cancellationToken),
            _ => throw new KeyNotFoundException("این جدول در فهرست مجاز دریافت صفحه‌بندی‌شده نیست.")
        };
    }

    private static async Task<object> ReadTenantPage<TEntity>(
        IQueryable<TEntity> source,
        int companyId,
        string tableKey,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var query = source.AsNoTracking()
            .Where(entity => EF.Property<int>(entity!, "CompanyId") == companyId);
        var totalRows = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(entity => EF.Property<object>(entity!, "Id"))
            .Skip(checked((page - 1) * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var properties = typeof(TEntity).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanRead && IsScalar(property.PropertyType) && !IsSensitive(property.Name))
            .ToArray();
        var values = rows.Select(row =>
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var property in properties)
                result[property.Name] = property.GetValue(row);
            return result;
        }).ToArray();

        return new
        {
            tableKey,
            page,
            pageSize,
            totalRows,
            totalPages = (int)Math.Ceiling(totalRows / (double)pageSize),
            columns = properties.Select(property => property.Name).ToArray(),
            rows = values
        };
    }

    private static async Task<object> ReadTenantRows<TEntity>(
        IQueryable<TEntity> source,
        int companyId,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var query = source.AsNoTracking()
            .Where(entity => EF.Property<int>(entity!, "CompanyId") == companyId);
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(entity => EF.Property<int>(entity!, "Id"))
            .Take(RowLimit)
            .ToListAsync(cancellationToken);

        var truncated = totalCount > RowLimit;

        var properties = typeof(TEntity).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanRead && IsScalar(property.PropertyType) && !IsSensitive(property.Name))
            .ToArray();

        var values = rows.Select(row =>
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var property in properties)
                result[property.Name] = property.GetValue(row);
            return result;
        }).ToArray();

        return new { Count = totalCount, TotalCount = totalCount, Truncated = truncated, Rows = values };
    }

    private static bool IsScalar(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) ||
               type == typeof(decimal) || type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) || type == typeof(DateOnly) ||
               type == typeof(TimeOnly) || type == typeof(TimeSpan) ||
               type == typeof(Guid);
    }

    private static bool IsSensitive(string name)
    {
        var key = name.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();
        return key.Contains("password", StringComparison.Ordinal) ||
               key.Contains("secret", StringComparison.Ordinal) ||
               key.Contains("token", StringComparison.Ordinal) ||
               key.Contains("email", StringComparison.Ordinal) ||
               key.Contains("phone", StringComparison.Ordinal) ||
               key.Contains("mobile", StringComparison.Ordinal) ||
               key.Contains("national", StringComparison.Ordinal) ||
               key.Contains("birth", StringComparison.Ordinal) ||
               key.Contains("photo", StringComparison.Ordinal) ||
               key.Contains("attachment", StringComparison.Ordinal) ||
               key.Contains("address", StringComparison.Ordinal) ||
               key.Contains("iban", StringComparison.Ordinal) ||
               key.Contains("bankaccountnumber", StringComparison.Ordinal) ||
               key.Contains("accountnumber", StringComparison.Ordinal) ||
               key.Contains("userid", StringComparison.Ordinal) ||
               key.Contains("createdby", StringComparison.Ordinal) ||
               key.Contains("updatedby", StringComparison.Ordinal) ||
               key.Contains("approvedby", StringComparison.Ordinal) ||
               key.Contains("assignedto", StringComparison.Ordinal) ||
               key.Contains("responsibleuser", StringComparison.Ordinal) ||
               key.Contains("contactperson", StringComparison.Ordinal);
    }
}
