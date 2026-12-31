using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record PortalIntelligenceInsight(
    string Code,
    string Severity,
    string Title,
    string Evidence,
    string Recommendation,
    string TargetUrl,
    int Count);

/// <summary>
/// Tenant-scoped, explainable operational signals. This service never changes
/// business records; it only reports evidence and a suggested next action.
/// </summary>
public sealed class PortalIntelligenceService(PortalDbContext db, ICompanyScope companyScope)
{
    public async Task<IReadOnlyList<PortalIntelligenceInsight>> GetAsync(
        string moduleKey,
        ClaimsPrincipal user,
        IReadOnlySet<string> allowedMenuKeys,
        CancellationToken cancellationToken = default)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return [];

        var now = DateTime.UtcNow;
        var key = (moduleKey ?? string.Empty).Trim().ToLowerInvariant();
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || !CanAccess(key, user, allowedMenuKeys))
            return [];

        if (key is "dashboard" or "reports" or "home")
        {
            var all = new List<PortalIntelligenceInsight>();
            foreach (var area in new[]
            {
                "finance", "sales", "procurement", "warehouse", "manufacturing", "maintenance",
                "projects", "crm", "service", "personnel", "documents", "correspondence",
                "suggestions", "reminders", "messages", "knowledge", "notifications",
                "governance", "profile", "directory", "activity", "feasibility"
            })
            {
                if (CanAccess(area, user, allowedMenuKeys))
                    all.AddRange(await GetCoreAsync(area, companyId, userId, now, cancellationToken));
            }
            return all.OrderBy(x => SeverityOrder(x.Severity)).ThenByDescending(x => x.Count).Take(12).ToArray();
        }

        return await GetCoreAsync(key, companyId, userId, now, cancellationToken);
    }

    private async Task<IReadOnlyList<PortalIntelligenceInsight>> GetCoreAsync(
        string key, int companyId, string userId, DateTime now, CancellationToken ct)
    {
        var insights = new List<PortalIntelligenceInsight>();
        void Add(string code, string severity, string title, int count, string evidence, string action, string url)
        {
            if (count > 0)
                insights.Add(new PortalIntelligenceInsight(code, severity, title, evidence, action, url, count));
        }

        switch (key)
        {
            case "finance":
                var today = DateOnly.FromDateTime(now);
                var dueChecks = await db.FinanceChecks.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.DueDate >= today && x.DueDate <= today.AddDays(7)
                        && x.Status != FinanceCheckStatus.Collected
                        && x.Status != FinanceCheckStatus.Cancelled
                        && x.Status != FinanceCheckStatus.Voided)
                    .CountAsync(ct);
                Add("finance-checks-due", "warning", "چک‌های نزدیک سررسید", dueChecks,
                    $"{dueChecks} چک تا ۷ روز آینده سررسید می‌شود.",
                    "فهرست چک‌ها را بازبینی و برای تأمین وجه یا وصول برنامه‌ریزی کنید.", "/Finance/Checks");

                var unmatchedLines = await db.FinanceBankStatementLines.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == FinanceBankStatementLineStatus.Unmatched, ct);
                Add("finance-bank-unmatched", "warning", "مغایرت‌های تطبیق‌نشدهٔ بانکی", unmatchedLines,
                    $"{unmatchedLines} ردیف صورت‌حساب بانکی هنوز به سند متناظر وصل نشده است.",
                    "ردیف‌ها را با اسناد مالی تطبیق دهید و موارد نامشخص را برای بررسی ارجاع کنید.", "/Finance/Statements");

                var budgetOverruns = await db.FinanceBudgetLines.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ForecastAmount.HasValue && x.ForecastAmount.Value > x.BudgetAmount, ct);
                Add("finance-budget-forecast", "critical", "پیش‌بینی عبور از بودجه", budgetOverruns,
                    $"{budgetOverruns} ردیف بودجه دارای پیش‌بینی بالاتر از اعتبار مصوب است.",
                    "انحراف را بر اساس مرکز هزینه و حساب بررسی و برای اصلاح بودجه تصمیم‌گیری کنید.", "/Finance/Budgets");
                break;

            case "crmadmin":
                var failedSyncs = await db.CrmSyncRuns.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.StartedAtUtc >= now.AddDays(-7)
                        && (x.FailedCount > 0 || x.Status == CrmSyncRunStatus.Failed || x.Status == CrmSyncRunStatus.CompletedWithErrors), ct);
                Add("crm-sync-failures", "critical", "همگام‌سازی‌های ناموفق ارتباط با مشتری", failedSyncs,
                    $"{failedSyncs} اجرای همگام‌سازی در ۷ روز اخیر دارای خطا بوده است.",
                    "خلاصهٔ خطا، رکوردهای ناموفق و نگاشت شناسه‌ها را بررسی کنید.", "/CRM/ImportCalls");
                break;

            case "quotations":
                var expiringQuotes = await db.CrmQuotations.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ValidUntilUtc.HasValue
                        && x.ValidUntilUtc.Value >= now && x.ValidUntilUtc.Value <= now.AddDays(7)
                        && x.Status != CrmQuotationStatus.Accepted && x.Status != CrmQuotationStatus.Rejected
                        && x.Status != CrmQuotationStatus.Cancelled && x.Status != CrmQuotationStatus.Expired
                        && x.Status != CrmQuotationStatus.Superseded, ct);
                Add("crm-quotations-expiring", "warning", "پیش‌فاکتورهای نزدیک انقضا", expiringQuotes,
                    $"{expiringQuotes} پیش‌فاکتور تا ۷ روز آینده منقضی می‌شود.",
                    "وضعیت مذاکره، تأیید مالی و پیگیری مشتری را قبل از انقضا بررسی کنید.", "/CRM/Quotations");
                break;

            case "quotationtemplates":
                var incompleteQuotes = await db.CrmQuotations.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId
                        && x.Status != CrmQuotationStatus.Cancelled && x.Status != CrmQuotationStatus.Superseded
                        && (x.PaymentTerms == "" || x.DeliveryTerms == ""), ct);
                Add("crm-quotation-terms-missing", "warning", "پیش‌فاکتورهای فاقد شرایط تجاری کامل", incompleteQuotes,
                    $"{incompleteQuotes} پیش‌فاکتور فاقد شرط پرداخت یا تحویل ثبت‌شده است.",
                    "قالب و متن شرایط تجاری را قبل از ارسال برای مشتری کنترل کنید.", "/CRM/QuotationTemplate");
                break;
            case "crm":
                var followUps = await db.CrmActivities.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.NextFollowUpAt.HasValue && x.NextFollowUpAt.Value < now, ct);
                Add("crm-followups-overdue", "warning", "پیگیری‌های عقب‌افتادهٔ مشتریان", followUps,
                    $"{followUps} پیگیری مشتری از موعد تعیین‌شده عبور کرده است.",
                    "پیگیری‌ها را بر اساس ارزش فرصت و مدت تأخیر اولویت‌بندی کنید.", "/CRM/Activities");

                var staleOpportunities = await db.CrmOpportunities.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ExpectedCloseAtUtc.HasValue
                        && x.ExpectedCloseAtUtc.Value < now
                        && x.Stage != CrmOpportunityStage.Won && x.Stage != CrmOpportunityStage.Lost, ct);
                Add("crm-opportunities-stale", "critical", "فرصت‌های فروش عبورکرده از تاریخ تصمیم", staleOpportunities,
                    $"{staleOpportunities} فرصت باز از تاریخ پیش‌بینی‌شدهٔ خاتمه عبور کرده است.",
                    "مرحله، احتمال موفقیت و تاریخ تصمیم را با مسئول فرصت بازبینی کنید.", "/CRM/Opportunities");
                break;

            case "sales":
                var lateOrders = await db.SalesOrders.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.RequestedDeliveryDateUtc.HasValue
                        && x.RequestedDeliveryDateUtc.Value < now
                        && x.Status != SalesOrderStatus.Delivered && x.Status != SalesOrderStatus.Cancelled, ct);
                Add("sales-orders-late", "critical", "سفارش‌های عبورکرده از موعد تحویل", lateOrders,
                    $"{lateOrders} سفارش هنوز تحویل نهایی نشده و از موعد درخواستی عبور کرده است.",
                    "علت تأخیر را بین تولید، انبار، مالی و حمل تفکیک و مسئول اقدام تعیین کنید.", "/Sales/Orders");
                break;

            case "procurement":
                var latePurchaseOrders = await db.PurchaseOrders.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ExpectedDeliveryAtUtc.HasValue
                        && x.ExpectedDeliveryAtUtc.Value < now
                        && x.Status != PurchaseOrderStatus.Received && x.Status != PurchaseOrderStatus.Cancelled, ct);
                Add("procurement-orders-late", "critical", "سفارش‌های خرید معوق", latePurchaseOrders,
                    $"{latePurchaseOrders} سفارش خرید از موعد تحویل گذشته و کامل دریافت نشده است.",
                    "تأمین‌کننده، مقدار باقیمانده و اثر کمبود بر برنامهٔ تولید را بررسی کنید.", "/Procurement/Orders");
                break;

            case "warehouse":
                var itemLevels = await db.InventoryItems.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.IsActive)
                    .Select(x => new { x.Id, x.Name, x.ReorderPoint, x.MinimumStockLevel })
                    .ToListAsync(ct);
                var movements = await db.InventoryMovements.AsNoTracking()
                    .Where(x => x.CompanyId == companyId)
                    .GroupBy(x => x.InventoryItemId)
                    .Select(g => new
                    {
                        ItemId = g.Key,
                        Quantity = g.Sum(x => x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease
                            ? x.Quantity : -x.Quantity)
                    }).ToListAsync(ct);
                var stock = movements.ToDictionary(x => x.ItemId, x => x.Quantity);
                var lowStock = itemLevels.Count(x =>
                {
                    var threshold = x.MinimumStockLevel ?? x.ReorderPoint;
                    return threshold > 0 && stock.GetValueOrDefault(x.Id) <= threshold;
                });
                Add("warehouse-low-stock", "warning", "اقلام زیر نقطهٔ سفارش", lowStock,
                    $"{lowStock} قلم فعال در سطح حداقل موجودی یا پایین‌تر قرار دارد.",
                    "نیاز خالص، رزروهای تولید و زمان تأمین را بررسی و درخواست خرید یا انتقال ثبت کنید.", "/Warehouse/Inventory");
                var negativeStock = itemLevels.Count(x => stock.GetValueOrDefault(x.Id) < 0);
                Add("warehouse-negative-stock", "critical", "موجودی محاسباتی منفی", negativeStock,
                    $"{negativeStock} قلم دارای ماندهٔ محاسباتی منفی است.",
                    "گردش‌ها، حواله‌ها و رسیدهای ثبت‌شده را کنترل و مغایرت را اصلاح کنید.", "/Warehouse/Movements");
                break;

            case "manufacturing":
            case "productionplanning":
                var delayedProduction = await db.ProductionOrders.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.PlannedStartUtc < now.AddDays(-1)
                        && x.Status != ProductionOrderStatus.Completed && x.Status != ProductionOrderStatus.Cancelled, ct);
                Add("production-orders-delayed", "critical", "دستورهای تولید عقب‌افتاده", delayedProduction,
                    $"{delayedProduction} دستور تولید از زمان برنامه‌ریزی‌شده عبور کرده و هنوز تکمیل نشده است.",
                    "کمبود مواد، ظرفیت مرکز کاری و توقفات را بررسی و برنامه را بازتنظیم کنید.", "/Manufacturing");
                var lowYield = await db.ProductionOrders.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == ProductionOrderStatus.Completed
                        && x.PlannedQuantity > 0 && x.GoodQuantity < x.PlannedQuantity * 0.9m, ct);
                Add("production-yield-low", "warning", "افت بازده سفارش‌های تکمیل‌شده", lowYield,
                    $"{lowYield} سفارش تکمیل‌شده خروجی سالم کمتر از ۹۰٪ مقدار برنامه‌ریزی‌شده دارد.",
                    "ضایعات، دوباره‌کاری، توقف و مصرف مواد را برای یافتن علت بررسی کنید.", "/Manufacturing");
                break;

            case "maintenance":
            case "equipment":
                var overdueWorkOrders = await db.MaintenanceWorkOrders.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ScheduledAtUtc < now
                        && (x.Status == MaintenanceWorkOrderStatus.Open || x.Status == MaintenanceWorkOrderStatus.InProgress), ct);
                Add("maintenance-workorders-overdue", "critical", "دستورکارهای تعمیراتی معوق", overdueWorkOrders,
                    $"{overdueWorkOrders} دستورکار تعمیرات از موعد برنامه‌ریزی‌شده عبور کرده است.",
                    "اثر توقف بر تولید را بسنجید و برای دستورکارهای بحرانی قطعه و نیروی لازم را تخصیص دهید.", "/Maintenance");
                var pmDue = await db.MaintenancePlans.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.IsActive && x.NextDueAtUtc <= now.AddDays(7), ct);
                Add("maintenance-pm-due", "warning", "سرویس‌های پیشگیرانهٔ نزدیک موعد", pmDue,
                    $"{pmDue} برنامهٔ نگهداری پیشگیرانه تا ۷ روز آینده سررسید می‌شود.",
                    "تقویم توقف، مهارت موردنیاز و قطعات مصرفی را از قبل هماهنگ کنید.", "/Maintenance");
                break;

            case "roadmap":
                var highRisksDue = await db.ProjectRisks.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Probability * x.Impact >= 12
                        && (!x.ReviewAt.HasValue || x.ReviewAt.Value < now), ct);
                Add("projects-high-risk-review", "critical", "ریسک‌های مهم پروژه نیازمند بازبینی", highRisksDue,
                    $"{highRisksDue} ریسک با امتیاز احتمال×اثر بالا موعد بازبینی ندارد یا از موعد آن گذشته است.",
                    "برنامهٔ پاسخ، مالک ریسک و اثر آن بر مسیر بحرانی را بازبینی کنید.", "/Projects/Roadmap");
                break;
            case "projects":
                var overdueProjects = await db.Projects.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.DateEnd.HasValue && x.DateEnd.Value < now && x.ProgressPercent < 100, ct);
                Add("projects-overdue", "critical", "پروژه‌های عقب‌افتاده", overdueProjects,
                    $"{overdueProjects} پروژه از تاریخ پایان برنامه عبور کرده و پیشرفت آن کمتر از ۱۰۰٪ است.",
                    "مسیر بحرانی، شناوری، موانع و ظرفیت منابع را بازبینی کنید.", "/Projects");
                var overdueMilestones = await db.ProjectMilestones.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.PlannedAt < now && x.CompletedAt == null, ct);
                Add("projects-milestones-overdue", "warning", "نقاط عطف انجام‌نشده", overdueMilestones,
                    $"{overdueMilestones} نقطهٔ عطف از موعد برنامه عبور کرده و تکمیل نشده است.",
                    "مالک هر نقطهٔ عطف را مشخص و برنامهٔ جبرانی ثبت کنید.", "/Projects");
                break;

            case "service":
            case "technician":
            case "requests":
                var oldRequests = await db.ServiceRequests.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.ClosedAt == null && x.CreatedAt < now.AddDays(-2), ct);
                Add("service-requests-aging", "warning", "درخواست‌های خدمت با انتظار بیش از ۴۸ ساعت", oldRequests,
                    $"{oldRequests} درخواست باز بیش از ۴۸ ساعت در صف مانده است.",
                    "بر اساس اولویت و اثر توقف، مسئول یا سطح رسیدگی را بازتخصیص دهید.", "/Technician");
                break;

            case "payroll":
                var overduePayrollPeriods = await db.PayrollPeriods.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.PayDate < now && x.Status != "Closed", ct);
                Add("payroll-period-overdue", "critical", "دوره‌های حقوق عبورکرده از تاریخ پرداخت", overduePayrollPeriods,
                    $"{overduePayrollPeriods} دورهٔ حقوق از تاریخ پرداخت گذشته و هنوز بسته نشده است.",
                    "کسورات، تأیید فیش‌ها و وضعیت پرداخت را کنترل کنید.", "/Personnel/Payroll");
                var draftPayrollSlips = await db.PayrollSlips.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == "Draft" && x.CreatedAtUtc < now.AddDays(-3), ct);
                Add("payroll-drafts-aging", "warning", "فیش‌های حقوق معطل تأیید", draftPayrollSlips,
                    $"{draftPayrollSlips} فیش حقوق بیش از ۳ روز در وضعیت پیش‌نویس مانده است.",
                    "اقلام حقوق و دستمزد را کنترل و برای تأیید ارجاع کنید.", "/Personnel/Payroll");
                break;

            case "personnelintegration":
                var staleDirectorySync = await db.CompanyIntegrationConnections.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Kind == CompanyIntegrationKind.ActiveDirectory && x.IsEnabled
                        && (x.LastTestSucceeded == false || !x.LastTestedAtUtc.HasValue || x.LastTestedAtUtc.Value < now.AddDays(-7)), ct);
                Add("personnel-directory-integration", "warning", "اتصال منابع انسانی/دایرکتوری نیازمند آزمون", staleDirectorySync,
                    $"{staleDirectorySync} اتصال فعال دایرکتوری ناموفق بوده یا بیش از ۷ روز آزمون نشده است.",
                    "اتصال را بدون تغییر دادهٔ پرسنلی آزمایش و نتیجه را ثبت کنید.", "/Personnel/Integration");
                break;
            case "personnel":
                var pendingLeave = await db.PersonnelLeaveRequests.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == PersonnelLeaveStatus.Pending
                        && x.RequestedAtUtc < now.AddDays(-3), ct);
                Add("personnel-leave-pending", "warning", "درخواست‌های مرخصی معطل", pendingLeave,
                    $"{pendingLeave} درخواست مرخصی بیش از ۳ روز در انتظار تصمیم است.",
                    "تداخل تقویم واحد و پوشش شیفت را بررسی و درخواست را تعیین تکلیف کنید.", "/Personnel/Leave");
                break;

            case "documents":
            case "forms":
                var pendingDocuments = await db.ControlledDocuments.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == "PendingApproval" && x.UploadedAtUtc < now.AddDays(-3), ct);
                Add("documents-approval-aging", "warning", "مستندات معطل تصویب", pendingDocuments,
                    $"{pendingDocuments} سند بیش از ۳ روز در انتظار تصویب است.",
                    "بازبین/تصویب‌کننده را مشخص و نسخهٔ جاری را از نسخهٔ منسوخ جدا نگه دارید.", "/Forms");
                var staleRevisions = await db.DocumentChangeRequests.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.Status == "PendingApproval" && x.RequestedAtUtc < now.AddDays(-7), ct);
                Add("documents-revision-aging", "warning", "درخواست‌های بازنگری معوق", staleRevisions,
                    $"{staleRevisions} درخواست بازنگری بیش از ۷ روز تعیین تکلیف نشده است.",
                    "درخواست را به کنترل‌کنندهٔ مستندات ارجاع دهید.", "/Forms#change-requests");
                break;

            case "correspondence":
            case "communications":
                var overdueRoutes = await db.CorrespondenceRoutes.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.DueAtUtc.HasValue
                        && x.DueAtUtc.Value < now && x.ActionedAtUtc == null, ct);
                Add("correspondence-overdue", "warning", "ارجاعات مکاتبات معوق", overdueRoutes,
                    $"{overdueRoutes} ارجاع مکاتبه از موعد پاسخ عبور کرده و اقدام نشده است.",
                    "گیرنده، مسئول پیگیری و مهلت پاسخ را بازبینی کنید.", "/Correspondence");
                break;

            case "suggestions":
                var overdueReviews = await db.EmployeeSuggestions.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId
                        && (x.Status == SuggestionStatus.Submitted || x.Status == SuggestionStatus.UnderReview)
                        && x.ReviewDueAtUtc.HasValue && x.ReviewDueAtUtc.Value < now, ct);
                Add("suggestions-review-overdue", "warning", "پیشنهادهای معطل ارزیابی", overdueReviews,
                    $"{overdueReviews} پیشنهاد از موعد ارزیابی عبور کرده است.",
                    "داور و موعد تصمیم را تعیین و پیشنهادهای دارای منفعت بالاتر را اولویت‌بندی کنید.", "/Suggestions");
                var effectivenessDue = await db.SuggestionEffectivenessReviews.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.DueAtUtc < now && x.ReviewedAtUtc == null, ct);
                Add("suggestions-effectiveness-due", "warning", "ارزیابی اثربخشی معوق", effectivenessDue,
                    $"{effectivenessDue} ارزیابی اثربخشی پیشنهادها از موعد گذشته است.",
                    "شواهد نتیجه، هزینهٔ اجرا و منفعت خالص را ثبت و تأیید کنید.", "/Suggestions");
                break;

            case "reminders":
            case "notes":
                var overdueReminders = await db.Notes.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.UserId == userId && x.ReminderAtUtc.HasValue
                        && x.ReminderAtUtc.Value < now && !x.IsCompleted, ct);
                Add("reminders-overdue", "warning", "یادآوری‌های سررسیدگذشته", overdueReminders,
                    $"{overdueReminders} یادآوری تکمیل‌نشده از زمان مقرر عبور کرده است.",
                    "یادآوری را تکمیل یا با زمان جدید و دلیل مشخص به تعویق بیندازید.", "/");
                break;

            case "messages":
                var unreadMessages = await db.DirectMessages.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.RecipientId == userId && x.ReadAt == null, ct);
                Add("messages-unread", "info", "پیام‌های خوانده‌نشده", unreadMessages,
                    $"{unreadMessages} پیام هنوز خوانده نشده است.",
                    "پیام‌های دارای اقدام یا موعد را به کارتابل پیگیری منتقل کنید.", "/Messages");
                break;

            case "notifications":
                var oldNotifications = await db.Notifications.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.UserId == userId
                        && x.ReadAt == null && x.CreatedAt < now.AddDays(-3), ct);
                Add("notifications-aging", "warning", "اعلان‌های خوانده‌نشدهٔ قدیمی", oldNotifications,
                    $"{oldNotifications} اعلان بیش از ۳ روز خوانده نشده است.",
                    "اعلان‌های عملیاتی را بازبینی و موارد منقضی را تعیین تکلیف کنید.", "/Notifications");
                break;

            case "knowledge":
            case "knowledgebase":
                var staleArticles = await db.KnowledgeArticles.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.IsPublished && x.UpdatedAtUtc < now.AddDays(-365), ct);
                Add("knowledge-stale", "info", "مقاله‌های دانش سازمانی نیازمند بازبینی", staleArticles,
                    $"{staleArticles} مقالهٔ منتشرشده بیش از یک سال به‌روزرسانی نشده است.",
                    "اعتبار دستورالعمل و انطباق آن با فرایند جاری را بازبینی کنید.", "/KnowledgeBase");
                break;

            case "branding":
                var brand = await CompanyDocumentProfileStore.LoadAsync(companyId, ct);
                var missingBrandFields = (string.IsNullOrWhiteSpace(brand.SellerName) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.SellerAddress) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.SellerPhone) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.SellerEmail) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.BankName) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.AccountHolder) ? 1 : 0)
                    + (string.IsNullOrWhiteSpace(brand.BankAccount) ? 1 : 0);
                Add("branding-document-profile", "warning", "اطلاعات سربرگ و اسناد ناقص", missingBrandFields,
                    $"{missingBrandFields} فیلد اصلی اطلاعات فروشنده/بانک در پروفایل اسناد تکمیل نشده است.",
                    "اطلاعات ثابت اسناد را تکمیل کنید تا فرم‌ها و پیش‌فاکتورهای خروجی یکپارچه باشند.", "/Admin/Branding");
                break;
            case "integrations":
            case "governance":
                var staleIntegrations = await db.CompanyIntegrationConnections.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.IsEnabled
                        && (x.LastTestSucceeded == false || !x.LastTestedAtUtc.HasValue || x.LastTestedAtUtc.Value < now.AddDays(-7)), ct);
                Add("governance-integration-health", "warning", "اتصال‌های سازمانی نیازمند آزمون", staleIntegrations,
                    $"{staleIntegrations} اتصال فعال ناموفق بوده یا بیش از ۷ روز آزمون نشده است.",
                    "اتصال را در محیط کنترل‌شده آزمایش و نتیجه را ثبت کنید.", "/Admin/Integrations");
                break;

            case "memberships":
                var inactiveMemberships = await db.CompanyMemberships.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && !x.IsActive, ct);
                Add("governance-inactive-memberships", "info", "عضویت‌های غیرفعال برای بازبینی", inactiveMemberships,
                    $"{inactiveMemberships} عضویت غیرفعال در شرکت ثبت شده است.",
                    "عضویت‌های قدیمی را با وضعیت اشتغال و نیاز دسترسی تطبیق دهید.", "/Admin/Memberships");
                break;

            case "usergroups":
                var emptyGroups = await db.CompanyUserGroups.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.IsActive && !x.Members.Any(), ct);
                Add("governance-empty-groups", "info", "گروه‌های سازمانی بدون عضو", emptyGroups,
                    $"{emptyGroups} گروه فعال فاقد عضو است.",
                    "مالک گروه و اعضای موردنیاز را مشخص یا گروه بلااستفاده را غیرفعال کنید.", "/Admin/UserGroups");
                break;

            case "rolepermissions":
                var activeRoles = await db.CompanyMemberships.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.IsActive).Select(x => x.Role).Distinct().ToListAsync(ct);
                var configuredRoles = await db.CompanyMenuPermissions.AsNoTracking()
                    .Where(x => x.CompanyId == companyId).Select(x => x.Role).Distinct().ToListAsync(ct);
                var rolesWithoutRules = activeRoles.Count(x => !configuredRoles.Contains(x));
                Add("governance-role-permissions", "warning", "نقش‌های فاقد تنظیم اختصاصی دسترسی", rolesWithoutRules,
                    $"{rolesWithoutRules} نقش فعال فاقد تنظیم اختصاصی منو است.",
                    "دسترسی هر نقش را با اصل حداقل دسترسی بازبینی و ثبت کنید.", "/Admin/RolePermissions");
                break;

            case "updates":
                var recentUpdates = await db.ActivityLogs.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.OccurredAt >= now.AddHours(-24), ct);
                Add("updates-recent-activity", "info", "تغییرات ثبت‌شده در ۲۴ ساعت اخیر", recentUpdates,
                    $"{recentUpdates} رویداد عملیاتی در ۲۴ ساعت اخیر ثبت شده است.",
                    "تغییرات حساس و موارد نیازمند پیگیری را در گزارش فعالیت بازبینی کنید.", "/Reports/Updates");
                break;
            case "activity":
                var failedActions = await db.ActivityLogs.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.OccurredAt >= now.AddHours(-24)
                        && (EF.Functions.Like(x.ActionKey, "%fail%") || EF.Functions.Like(x.ActionKey, "%denied%") || EF.Functions.Like(x.ActionKey, "%error%")), ct);
                Add("activity-security-anomalies", "warning", "رویدادهای ناموفق یا ردشدهٔ ۲۴ ساعت اخیر", failedActions,
                    $"{failedActions} رویداد دارای نشانهٔ شکست، خطا یا رد دسترسی ثبت شده است.",
                    "الگوی رخدادها، کاربر، زمان و منبع را بررسی کنید؛ رخداد تکراری را به مدیر امنیت ارجاع دهید.", "/Activity");
                break;

            case "profile":
                var profile = await db.Users.AsNoTracking()
                    .Where(x => x.Id == userId)
                    .Select(x => new { x.DisplayName, x.Email, x.PhoneNumber, x.Department })
                    .SingleOrDefaultAsync(ct);
                if (profile is not null)
                {
                    var missing = (string.IsNullOrWhiteSpace(profile.DisplayName) ? 1 : 0)
                        + (string.IsNullOrWhiteSpace(profile.Email) ? 1 : 0)
                        + (string.IsNullOrWhiteSpace(profile.PhoneNumber) ? 1 : 0)
                        + (string.IsNullOrWhiteSpace(profile.Department) ? 1 : 0);
                    Add("profile-completeness", "info", "تکمیل اطلاعات کاربری", missing,
                        $"{missing} فیلد اصلی پروفایل کاربر تکمیل نشده است.",
                        "نام نمایشی، ایمیل، تلفن و واحد سازمانی را بازبینی کنید.", "/Profile");
                }
                break;

            case "directory":
                var incompleteContacts = await db.PersonalDirectoryContacts.AsNoTracking()
                    .CountAsync(x => x.CompanyId == companyId && x.OwnerUserId == userId
                        && (x.WorkPhone == null || x.WorkPhone == "")
                        && (x.MobilePhone == null || x.MobilePhone == "")
                        && (x.Email == null || x.Email == ""), ct);
                Add("directory-incomplete-contacts", "info", "مخاطبان با اطلاعات تماس ناقص", incompleteContacts,
                    $"{incompleteContacts} مخاطب شخصی فاقد تلفن کاری، همراه و ایمیل است.",
                    "اطلاعات تماس مخاطبان پرتکرار را تکمیل کنید.", "/PhoneDirectory");
                break;
        }

        return insights;
    }

    private static bool CanAccess(string key, ClaimsPrincipal user, IReadOnlySet<string> allowedMenuKeys)
    {
        if (user.IsInRole("SuperAdmin")) return true;
        var required = key switch
        {
            "finance" => new[] { "Finance" },
            "crm" => new[] { "CRM" },
            "crmadmin" => new[] { "CrmAdmin" },
            "quotations" => new[] { "Quotations" },
            "quotationtemplates" => new[] { "QuotationTemplates" },
            "sales" => new[] { "Sales" },
            "procurement" => new[] { "Procurement" },
            "warehouse" => new[] { "Warehouse" },
            "manufacturing" or "productionplanning" => new[] { "Manufacturing" },
            "maintenance" or "equipment" => new[] { "Equipment" },
            "projects" => new[] { "Projects" },
            "roadmap" => new[] { "Roadmap" },
            "service" => new[] { "Technician", "Requests" },
            "technician" => new[] { "Technician" },
            "requests" => new[] { "Requests" },
            "personnel" => new[] { "Personnel" },
            "payroll" => new[] { "Payroll" },
            "personnelintegration" => new[] { "PersonnelIntegration" },
            "documents" or "forms" => new[] { "SuperAdmin" },
            "correspondence" or "communications" => new[] { "Correspondence" },
            "suggestions" => new[] { "Suggestions" },
            "reminders" or "notes" => new[] { "Notes" },
            "messages" => new[] { "Messages" },
            "notifications" => new[] { "Notifications" },
            "knowledge" or "knowledgebase" => new[] { "KnowledgeBase" },
            "dashboard" or "reports" or "home" => new[] { "Dashboard", "Reports" },
            "updates" => new[] { "Updates" },
            "integrations" => new[] { "Integrations" },
            "memberships" => new[] { "Memberships" },
            "usergroups" => new[] { "UserGroups" },
            "rolepermissions" => new[] { "RolePermissions" },
            "branding" => new[] { "Branding" },
            "governance" => new[] { "SuperAdmin" },
            "activity" => new[] { "Activity" },
            "profile" => new[] { "Profile" },
            "directory" => new[] { "Personnel" },
            _ => Array.Empty<string>()
        };
        return required.Any(allowedMenuKeys.Contains);
    }

    private static int SeverityOrder(string severity) => severity switch
    {
        "critical" => 0,
        "warning" => 1,
        "info" => 2,
        _ => 3
    };
}
