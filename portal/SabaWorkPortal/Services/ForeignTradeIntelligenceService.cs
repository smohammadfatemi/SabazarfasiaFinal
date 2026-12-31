using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.ForeignTrade;

namespace SabaWorkPortal.Services;

public sealed record ForeignTradeInsight(
    string Severity,
    string Icon,
    string Title,
    string Description,
    string Metric,
    string Action,
    string Target);

/// <summary>
/// Deterministic, tenant-scoped operational intelligence derived only from
/// the export module's already-loaded records. No demo or synthetic facts.
/// </summary>
public static class ForeignTradeIntelligenceService
{
    public static IReadOnlyList<ForeignTradeInsight> Analyze(
        IReadOnlyCollection<ForeignExportOrderListItem> orders,
        IReadOnlyCollection<CustomsDeclarationListItem> customs,
        IReadOnlyCollection<ForeignExportShipmentListItem> shipments,
        IReadOnlyCollection<ForeignExportExchangeCommitmentListItem> commitments,
        DateOnly today)
    {
        var insights = new List<ForeignTradeInsight>();

        var overdue = commitments
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active
                && x.RemainingAmount > 0m && x.DueDate.HasValue && x.DueDate.Value < today)
            .ToArray();
        if (overdue.Length > 0)
        {
            var amounts = string.Join("، ", overdue
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key)
                .Select(g => $"{g.Key}: {g.Sum(x => x.RemainingAmount):N2}"));
            insights.Add(new("critical", "◷", "سررسید تعهد ارزی گذشته است",
                $"برای {overdue.Length} تعهد فعال، مهلت بازگشت ارز سپری شده و مانده هنوز تسویه نشده است. ابتدا اسناد وصول و وضعیت رفع تعهد را تطبیق دهید.",
                amounts, "بررسی تعهدات ارزی", "#foreign-exchange"));
        }

        var activeOrders = orders.Where(x => x.Status is not ForeignExportOrderStatus.Cancelled
            and not ForeignExportOrderStatus.Closed).ToArray();
        var missingCustoms = activeOrders
            .Where(order => !customs.Any(c => c.ForeignExportOrderId == order.Id
                && c.Status != ForeignCustomsDeclarationStatus.Cancelled))
            .ToArray();
        if (missingCustoms.Length > 0)
        {
            insights.Add(new("warning", "▤", "سفارش فعال بدون اظهارنامه گمرکی",
                "برای بخشی از سفارش‌های صادراتی فعال، اظهارنامهٔ متصل ثبت نشده است. پیش از برنامه‌ریزی خروج کالا، مدارک گمرکی را تکمیل کنید.",
                $"{missingCustoms.Length} سفارش", "مشاهده سفارش‌ها و اظهارنامه‌ها", "#export-orders"));
        }

        var incompleteShipments = shipments
            .Where(x => x.Status != ForeignExportShipmentStatus.Cancelled
                && (string.IsNullOrWhiteSpace(x.BillOfLadingNumber)
                    || string.IsNullOrWhiteSpace(x.ContainerNumber)))
            .ToArray();
        if (incompleteShipments.Length > 0)
        {
            insights.Add(new("warning", "▣", "مدارک حمل ناقص است",
                "بارنامه یا شماره کانتینر برای بعضی محموله‌ها ثبت نشده است. قبل از نهایی‌سازی پرونده حمل، مدارک را کنترل کنید.",
                $"{incompleteShipments.Length} محموله", "تکمیل اطلاعات حمل", "#export-shipments"));
        }

        var openFx = commitments
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active && x.RemainingAmount > 0m)
            .ToArray();
        if (openFx.Length > 0)
        {
            var balances = string.Join("، ", openFx
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Key}: {g.Sum(x => x.RemainingAmount):N2}"));
            insights.Add(new("info", "¤", "مانده تعهدات ارزی در انتظار وصول",
                "این مانده از تعهدهای فعال و تخصیص‌های خالص‌شده محاسبه شده است؛ برگشت تخصیص‌ها از مانده کسر شده‌اند.",
                balances, "تحلیل و تخصیص وصول ارز", "#foreign-exchange"));
        }

        var inTransit = shipments.Count(x => x.Status is ForeignExportShipmentStatus.Dispatched
            or ForeignExportShipmentStatus.InTransit);
        if (inTransit > 0)
        {
            insights.Add(new("info", "⇢", "محموله‌های خارج‌شده از گمرک",
                "این محموله‌ها در وضعیت ارسال یا حمل قرار دارند. وضعیت حمل و تاریخ تحویل مورد انتظار را پیگیری کنید.",
                $"{inTransit} محموله", "پیگیری وضعیت حمل", "#export-shipments"));
        }

        if (insights.Count == 0)
        {
            insights.Add(new("success", "✓", "مورد بحرانی در داده‌های فعلی شناسایی نشد",
                "بر اساس اطلاعات ثبت‌شده در همین ماژول، هشدار فعالی از قواعد کنترل صادرات به دست نیامد. کامل بودن داده‌ها را نیز بررسی کنید.",
                "وضعیت پایدار", "مرور پرونده‌های صادراتی", "#export-orders"));
        }

        return insights;
    }
}
