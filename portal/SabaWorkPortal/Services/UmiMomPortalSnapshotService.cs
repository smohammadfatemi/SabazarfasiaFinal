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
            ["بازار.مشتریان"] = await ReadTenantRows(db.CrmCustomers, db, companyId, cancellationToken),
            ["بازار.فرصت‌های_فروش"] = await ReadTenantRows(db.CrmOpportunities, db, companyId, cancellationToken),
            ["بازار.فعالیت‌های_مشتری"] = await ReadTenantRows(db.CrmActivities, db, companyId, cancellationToken),
            ["فروش.پیش‌فاکتورها"] = await ReadTenantRows(db.CrmQuotations, db, companyId, cancellationToken),
            ["فروش.اقلام_پیش‌فاکتور"] = await ReadTenantRows(db.CrmQuotationLines, db, companyId, cancellationToken),
            ["فروش.سفارش‌ها"] = await ReadTenantRows(db.SalesOrders, db, companyId, cancellationToken),
            ["فروش.اقلام_سفارش"] = await ReadTenantRows(db.SalesOrderLines, db, companyId, cancellationToken),
            ["انبار.کالاها"] = await ReadTenantRows(db.InventoryItems, db, companyId, cancellationToken),
            ["انبار.مکان‌ها"] = await ReadTenantRows(db.WarehouseLocations, db, companyId, cancellationToken),
            ["انبار.بچ‌ها"] = await ReadTenantRows(db.InventoryLots, db, companyId, cancellationToken),
            ["انبار.گردش_کالا"] = await ReadTenantRows(db.InventoryMovements, db, companyId, cancellationToken),
            ["تأمین.تأمین‌کنندگان"] = await ReadTenantRows(db.ProcurementSuppliers, db, companyId, cancellationToken),
            ["تأمین.درخواست‌های_خرید"] = await ReadTenantRows(db.PurchaseRequests, db, companyId, cancellationToken),
            ["تأمین.اقلام_درخواست_خرید"] = await ReadTenantRows(db.PurchaseRequestLines, db, companyId, cancellationToken),
            ["تأمین.سفارش‌های_خرید"] = await ReadTenantRows(db.PurchaseOrders, db, companyId, cancellationToken),
            ["تأمین.اقلام_سفارش_خرید"] = await ReadTenantRows(db.PurchaseOrderLines, db, companyId, cancellationToken),
            ["تأمین.رسیدهای_کالا"] = await ReadTenantRows(db.ProcurementGoodsReceipts, db, companyId, cancellationToken),
            ["تأمین.اقلام_رسید_کالا"] = await ReadTenantRows(db.ProcurementGoodsReceiptLines, db, companyId, cancellationToken),
            ["تولید.ساختار_مواد"] = await ReadTenantRows(db.ManufacturingBoms, db, companyId, cancellationToken),
            ["تولید.اقلام_ساختار_مواد"] = await ReadTenantRows(db.ManufacturingBomLines, db, companyId, cancellationToken),
            ["تولید.دستورهای_تولید"] = await ReadTenantRows(db.ProductionOrders, db, companyId, cancellationToken),
            ["تولید.مصرف_مواد"] = await ReadTenantRows(db.ProductionMaterialIssues, db, companyId, cancellationToken),
            ["تولید.رزرو_مواد"] = await ReadTenantRows(db.ProductionMaterialReservations, db, companyId, cancellationToken),
            ["تولید.عملیات_ثبت‌شده"] = await ReadTenantRows(db.ProductionOperationEntries, db, companyId, cancellationToken),
            ["تولید.خروجی_تولید"] = await ReadTenantRows(db.ProductionOutputs, db, companyId, cancellationToken),
            ["تولید.هزینه‌های_واقعی"] = await ReadTenantRows(db.ProductionCostEntries, db, companyId, cancellationToken),
            ["تولید.تصاویر_بهای_تمام‌شده"] = await ReadTenantRows(db.ProductionCostingSnapshots, db, companyId, cancellationToken),
            ["تولید.اقلام_بهای_تمام‌شده"] = await ReadTenantRows(db.ProductionCostingSnapshotLines, db, companyId, cancellationToken),
            ["برنامه‌ریزی.تقاضای_تولید"] = await ReadTenantRows(db.ProductionDemands, db, companyId, cancellationToken),
            ["برنامه‌ریزی.اجرای_برنامه"] = await ReadTenantRows(db.ProductionPlanningRuns, db, companyId, cancellationToken),
            ["برنامه‌ریزی.اقلام_برنامه"] = await ReadTenantRows(db.ProductionPlanningLines, db, companyId, cancellationToken),
            ["برنامه‌ریزی.نیاز_مواد"] = await ReadTenantRows(db.ProductionMaterialRequirements, db, companyId, cancellationToken),
            ["برنامه‌ریزی.مراکز_کاری"] = await ReadTenantRows(db.ProductionWorkCenters, db, companyId, cancellationToken),
            ["برنامه‌ریزی.مسیر_عملیات"] = await ReadTenantRows(db.ProductionRoutingOperations, db, companyId, cancellationToken),
            ["برنامه‌ریزی.بار_ظرفیت"] = await ReadTenantRows(db.ProductionCapacityLoads, db, companyId, cancellationToken),
            ["برنامه‌ریزی.تقویم_کاری"] = await ReadTenantRows(db.ProductionPlanningCalendarDays, db, companyId, cancellationToken),
            ["نگهداری.دارایی‌ها"] = await ReadTenantRows(db.MaintenanceAssets, db, companyId, cancellationToken),
            ["نگهداری.برنامه‌های_پیشگیرانه"] = await ReadTenantRows(db.MaintenancePlans, db, companyId, cancellationToken),
            ["نگهداری.دستورکارها"] = await ReadTenantRows(db.MaintenanceWorkOrders, db, companyId, cancellationToken),
            ["نگهداری.قطعات_مصرفی"] = await ReadTenantRows(db.MaintenanceWorkOrderParts, db, companyId, cancellationToken),
            ["نگهداری.کارکرد_تعمیرات"] = await ReadTenantRows(db.MaintenanceWorkOrderLaborEntries, db, companyId, cancellationToken),
            ["نگهداری.رویدادهای_توقف"] = await ReadTenantRows(db.MaintenanceDowntimeEvents, db, companyId, cancellationToken),
            ["نگهداری.شاخص‌های_قابلیت_اطمینان"] = await ReadTenantRows(db.MaintenanceKpiDefinitions, db, companyId, cancellationToken),
            ["نگهداری.تحلیل_علت_ریشه‌ای"] = await ReadTenantRows(db.MaintenanceRootCauseAnalyses, db, companyId, cancellationToken),
            ["نگهداری.اقدامات_اصلاحی"] = await ReadTenantRows(db.MaintenanceCapaActions, db, companyId, cancellationToken),
            ["نگهداری.تأیید_بازگشت_به_سرویس"] = await ReadTenantRows(db.MaintenanceReturnToServices, db, companyId, cancellationToken),
            ["مالی.دوره‌های_مالی"] = await ReadTenantRows(db.FinanceFiscalPeriods, db, companyId, cancellationToken),
            ["مالی.حساب‌ها"] = await ReadTenantRows(db.FinanceAccounts, db, companyId, cancellationToken),
            ["مالی.حساب‌های_تفصیلی"] = await ReadTenantRows(db.FinanceDetailAccounts, db, companyId, cancellationToken),
            ["مالی.مراکز_هزینه"] = await ReadTenantRows(db.FinanceCostCenters, db, companyId, cancellationToken),
            ["مالی.اسناد_حسابداری"] = await ReadTenantRows(db.FinanceJournals, db, companyId, cancellationToken),
            ["مالی.اقلام_اسناد_حسابداری"] = await ReadTenantRows(db.FinanceJournalLines, db, companyId, cancellationToken),
            ["مالی.بودجه‌ها"] = await ReadTenantRows(db.FinanceBudgets, db, companyId, cancellationToken),
            ["مالی.اقلام_بودجه"] = await ReadTenantRows(db.FinanceBudgetLines, db, companyId, cancellationToken),
            ["مالی.دارایی‌های_ثابت"] = await ReadTenantRows(db.FinanceFixedAssets, db, companyId, cancellationToken),
            ["مالی.نرخ‌های_ارز"] = await ReadTenantRows(db.FinanceExchangeRates, db, companyId, cancellationToken),
            ["مالی.تراکنش‌های_صندوق"] = await ReadTenantRows(db.FinanceCashTransactions, db, companyId, cancellationToken),
            ["مالی.نرخ‌های_هزینه_ساخت"] = await ReadTenantRows(db.ManufacturingCostRates, db, companyId, cancellationToken),
            ["مالی.سیاست‌های_هزینه‌یابی"] = await ReadTenantRows(db.CompanyCostingPolicies, db, companyId, cancellationToken),
            ["پروژه.پروژه‌ها"] = await ReadTenantRows(db.Projects, db, companyId, cancellationToken),
            ["پروژه.فعالیت‌ها"] = await ReadTenantRows(db.ProjectTasks, db, companyId, cancellationToken),
            ["پروژه.مراحل"] = await ReadTenantRows(db.ProjectPhases, db, companyId, cancellationToken),
            ["پروژه.نقاط_عطف"] = await ReadTenantRows(db.ProjectMilestones, db, companyId, cancellationToken),
            ["پروژه.ریسک‌ها"] = await ReadTenantRows(db.ProjectRisks, db, companyId, cancellationToken),
            ["پروژه.گزارش‌های_پیشرفت"] = await ReadTenantRows(db.ProjectProgressReports, db, companyId, cancellationToken)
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
            "بازار.مشتریان" => await ReadTenantPage(db.CrmCustomers, db, companyId, tableKey, page, pageSize, cancellationToken),
            "بازار.فرصت‌های_فروش" => await ReadTenantPage(db.CrmOpportunities, db, companyId, tableKey, page, pageSize, cancellationToken),
            "بازار.فعالیت‌های_مشتری" => await ReadTenantPage(db.CrmActivities, db, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.پیش‌فاکتورها" => await ReadTenantPage(db.CrmQuotations, db, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.اقلام_پیش‌فاکتور" => await ReadTenantPage(db.CrmQuotationLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.سفارش‌ها" => await ReadTenantPage(db.SalesOrders, db, companyId, tableKey, page, pageSize, cancellationToken),
            "فروش.اقلام_سفارش" => await ReadTenantPage(db.SalesOrderLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.کالاها" => await ReadTenantPage(db.InventoryItems, db, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.مکان‌ها" => await ReadTenantPage(db.WarehouseLocations, db, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.بچ‌ها" => await ReadTenantPage(db.InventoryLots, db, companyId, tableKey, page, pageSize, cancellationToken),
            "انبار.گردش_کالا" => await ReadTenantPage(db.InventoryMovements, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.تأمین‌کنندگان" => await ReadTenantPage(db.ProcurementSuppliers, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.درخواست‌های_خرید" => await ReadTenantPage(db.PurchaseRequests, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_درخواست_خرید" => await ReadTenantPage(db.PurchaseRequestLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.سفارش‌های_خرید" => await ReadTenantPage(db.PurchaseOrders, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_سفارش_خرید" => await ReadTenantPage(db.PurchaseOrderLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.رسیدهای_کالا" => await ReadTenantPage(db.ProcurementGoodsReceipts, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تأمین.اقلام_رسید_کالا" => await ReadTenantPage(db.ProcurementGoodsReceiptLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.ساختار_مواد" => await ReadTenantPage(db.ManufacturingBoms, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.اقلام_ساختار_مواد" => await ReadTenantPage(db.ManufacturingBomLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.دستورهای_تولید" => await ReadTenantPage(db.ProductionOrders, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.مصرف_مواد" => await ReadTenantPage(db.ProductionMaterialIssues, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.رزرو_مواد" => await ReadTenantPage(db.ProductionMaterialReservations, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.عملیات_ثبت‌شده" => await ReadTenantPage(db.ProductionOperationEntries, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.خروجی_تولید" => await ReadTenantPage(db.ProductionOutputs, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.هزینه‌های_واقعی" => await ReadTenantPage(db.ProductionCostEntries, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.تصاویر_بهای_تمام‌شده" => await ReadTenantPage(db.ProductionCostingSnapshots, db, companyId, tableKey, page, pageSize, cancellationToken),
            "تولید.اقلام_بهای_تمام‌شده" => await ReadTenantPage(db.ProductionCostingSnapshotLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.تقاضای_تولید" => await ReadTenantPage(db.ProductionDemands, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.اجرای_برنامه" => await ReadTenantPage(db.ProductionPlanningRuns, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.اقلام_برنامه" => await ReadTenantPage(db.ProductionPlanningLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.نیاز_مواد" => await ReadTenantPage(db.ProductionMaterialRequirements, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.مراکز_کاری" => await ReadTenantPage(db.ProductionWorkCenters, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.مسیر_عملیات" => await ReadTenantPage(db.ProductionRoutingOperations, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.بار_ظرفیت" => await ReadTenantPage(db.ProductionCapacityLoads, db, companyId, tableKey, page, pageSize, cancellationToken),
            "برنامه‌ریزی.تقویم_کاری" => await ReadTenantPage(db.ProductionPlanningCalendarDays, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.دارایی‌ها" => await ReadTenantPage(db.MaintenanceAssets, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.برنامه‌های_پیشگیرانه" => await ReadTenantPage(db.MaintenancePlans, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.دستورکارها" => await ReadTenantPage(db.MaintenanceWorkOrders, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.قطعات_مصرفی" => await ReadTenantPage(db.MaintenanceWorkOrderParts, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.کارکرد_تعمیرات" => await ReadTenantPage(db.MaintenanceWorkOrderLaborEntries, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.رویدادهای_توقف" => await ReadTenantPage(db.MaintenanceDowntimeEvents, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.شاخص‌های_قابلیت_اطمینان" => await ReadTenantPage(db.MaintenanceKpiDefinitions, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.تحلیل_علت_ریشه‌ای" => await ReadTenantPage(db.MaintenanceRootCauseAnalyses, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.اقدامات_اصلاحی" => await ReadTenantPage(db.MaintenanceCapaActions, db, companyId, tableKey, page, pageSize, cancellationToken),
            "نگهداری.تأیید_بازگشت_به_سرویس" => await ReadTenantPage(db.MaintenanceReturnToServices, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.دوره‌های_مالی" => await ReadTenantPage(db.FinanceFiscalPeriods, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.حساب‌ها" => await ReadTenantPage(db.FinanceAccounts, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.حساب‌های_تفصیلی" => await ReadTenantPage(db.FinanceDetailAccounts, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.مراکز_هزینه" => await ReadTenantPage(db.FinanceCostCenters, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اسناد_حسابداری" => await ReadTenantPage(db.FinanceJournals, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اقلام_اسناد_حسابداری" => await ReadTenantPage(db.FinanceJournalLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.بودجه‌ها" => await ReadTenantPage(db.FinanceBudgets, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.اقلام_بودجه" => await ReadTenantPage(db.FinanceBudgetLines, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.دارایی‌های_ثابت" => await ReadTenantPage(db.FinanceFixedAssets, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.نرخ‌های_ارز" => await ReadTenantPage(db.FinanceExchangeRates, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.تراکنش‌های_صندوق" => await ReadTenantPage(db.FinanceCashTransactions, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.نرخ‌های_هزینه_ساخت" => await ReadTenantPage(db.ManufacturingCostRates, db, companyId, tableKey, page, pageSize, cancellationToken),
            "مالی.سیاست‌های_هزینه‌یابی" => await ReadTenantPage(db.CompanyCostingPolicies, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.پروژه‌ها" => await ReadTenantPage(db.Projects, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.فعالیت‌ها" => await ReadTenantPage(db.ProjectTasks, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.مراحل" => await ReadTenantPage(db.ProjectPhases, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.نقاط_عطف" => await ReadTenantPage(db.ProjectMilestones, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.ریسک‌ها" => await ReadTenantPage(db.ProjectRisks, db, companyId, tableKey, page, pageSize, cancellationToken),
            "پروژه.گزارش‌های_پیشرفت" => await ReadTenantPage(db.ProjectProgressReports, db, companyId, tableKey, page, pageSize, cancellationToken),
            _ => throw new KeyNotFoundException("این جدول در فهرست مجاز دریافت صفحه‌بندی‌شده نیست.")
        };
    }

    private static async Task<object> ReadTenantPage<TEntity>(
        IQueryable<TEntity> source,
        PortalDbContext db,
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
        var rows = await OrderByPrimaryKey(query, db)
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
        PortalDbContext db,
        int companyId,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var query = source.AsNoTracking()
            .Where(entity => EF.Property<int>(entity!, "CompanyId") == companyId);
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await OrderByPrimaryKey(query, db)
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

    private static IOrderedQueryable<TEntity> OrderByPrimaryKey<TEntity>(
        IQueryable<TEntity> query,
        PortalDbContext db)
        where TEntity : class
    {
        var keyProperties = db.Model.FindEntityType(typeof(TEntity))?.FindPrimaryKey()?.Properties
            ?? throw new InvalidOperationException($"Entity {typeof(TEntity).Name} has no primary key.");
        var firstKey = keyProperties[0].Name;
        var ordered = query.OrderBy(entity => EF.Property<object>(entity!, firstKey));
        foreach (var key in keyProperties.Skip(1))
        {
            var keyName = key.Name;
            ordered = ordered.ThenBy(entity => EF.Property<object>(entity!, keyName));
        }
        return ordered;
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
