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
        DateOnly today, DateTime? nowUtc = null)
    {
        var insights = new List<ForeignTradeInsight>();

        var overdue = commitments
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active
                && x.RemainingAmount > 0m && x.DueDate.HasValue && x.DueDate.Value < today)
            .ToArray();
        if (overdue.Length > 0)
        {
            var amounts = string.Join(" · ", overdue
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key)
                .Select(g => $"{g.Key}: {g.Sum(x => x.RemainingAmount):N2}"));
            insights.Add(new("critical", "!", "\u0633\u0631\u0631\u0633\u06cc\u062f \u062a\u0639\u0647\u062f \u0627\u0631\u0632\u06cc \u06af\u0630\u0634\u062a\u0647 \u0627\u0633\u062a",
                $"\u0628\u0631\u0627\u06cc {overdue.Length} \u062a\u0639\u0647\u062f \u0627\u0631\u0632\u06cc\u060c \u0645\u0628\u0644\u063a \u0633\u0631\u0631\u0633\u06cc\u062f\u0634\u062f\u0647 \u0647\u0646\u0648\u0632 \u062a\u0633\u0648\u06cc\u0647 \u0646\u0634\u062f\u0647 \u0648 \u0627\u0632 \u0645\u0648\u0639\u062f \u0622\u0646 \u06af\u0630\u0634\u062a\u0647 \u0627\u0633\u062a. \u0631\u06cc\u0633\u06a9 \u062a\u0623\u062e\u06cc\u0631 \u062f\u0631 \u0631\u0641\u0639 \u062a\u0639\u0647\u062f \u0627\u0641\u0632\u0627\u06cc\u0634 \u06cc\u0627\u0641\u062a\u0647 \u0627\u0633\u062a.",
                amounts, "\u0628\u0631\u0631\u0633\u06cc \u0648 \u062b\u0628\u062a \u062a\u0633\u0648\u06cc\u0647", "#foreign-exchange"));
        }

        var activeOrders = orders.Where(x => x.Status is not ForeignExportOrderStatus.Cancelled
            and not ForeignExportOrderStatus.Closed).ToArray();
        var missingCustoms = activeOrders
            .Where(order => !customs.Any(c => c.ForeignExportOrderId == order.Id
                && c.Status != ForeignCustomsDeclarationStatus.Cancelled))
            .ToArray();
        if (missingCustoms.Length > 0)
        {
            insights.Add(new("warning", "!", "\u0633\u0641\u0627\u0631\u0634 \u0641\u0639\u0627\u0644 \u0628\u062f\u0648\u0646 \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u06af\u0645\u0631\u06a9\u06cc",
                "\u0628\u0631\u0627\u06cc \u0633\u0641\u0627\u0631\u0634\u200c\u0647\u0627\u06cc \u0641\u0639\u0627\u0644\u060c \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u06af\u0645\u0631\u06a9\u06cc \u062b\u0628\u062a \u0646\u0634\u062f\u0647 \u0627\u0633\u062a. \u067e\u06cc\u0634 \u0627\u0632 \u062a\u06a9\u0645\u06cc\u0644 \u0627\u0631\u0633\u0627\u0644\u060c \u0634\u0645\u0627\u0631\u0647 \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u0648 \u0648\u0636\u0639\u06cc\u062a \u062a\u0634\u0631\u06cc\u0641\u0627\u062a \u06af\u0645\u0631\u06a9\u06cc \u0631\u0627 \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.",
                $"{missingCustoms.Length} \u0633\u0641\u0627\u0631\u0634", "\u062a\u06a9\u0645\u06cc\u0644 \u067e\u0631\u0648\u0646\u062f\u0647 \u06af\u0645\u0631\u06a9\u06cc", "#export-customs"));
        }

        var missingLicenses = activeOrders
            .Where(x => x.Status != ForeignExportOrderStatus.Draft && string.IsNullOrWhiteSpace(x.ExportLicenseNumber))
            .ToArray();
        if (missingLicenses.Length > 0)
        {
            insights.Add(new("warning", "!", "\u0645\u062c\u0648\u0632 \u0635\u0627\u062f\u0631\u0627\u062a\u06cc \u0646\u0627\u0642\u0635 \u0627\u0633\u062a",
                "\u0628\u0631\u0627\u06cc \u0628\u0631\u062e\u06cc \u0642\u0631\u0627\u0631\u062f\u0627\u062f\u0647\u0627\u06cc \u0641\u0639\u0627\u0644\u060c \u0634\u0645\u0627\u0631\u0647 \u0645\u062c\u0648\u0632 \u0635\u0627\u062f\u0631\u0627\u062a \u062b\u0628\u062a \u0646\u0634\u062f\u0647 \u0627\u0633\u062a. \u067e\u06cc\u0634 \u0627\u0632 \u0627\u0631\u0633\u0627\u0644 \u06a9\u0627\u0644\u0627\u060c \u0645\u062c\u0648\u0632 \u0645\u0631\u0628\u0648\u0637 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u0648 \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.",
                $"{missingLicenses.Length} \u0642\u0631\u0627\u0631\u062f\u0627\u062f", "\u062a\u06a9\u0645\u06cc\u0644 \u0645\u062c\u0648\u0632 \u0635\u0627\u062f\u0631\u0627\u062a", "#export-orders"));
        }

        var customsCorrections = customs
            .Where(x => x.Status == ForeignCustomsDeclarationStatus.NeedsCorrection)
            .ToArray();
        if (customsCorrections.Length > 0)
        {
            insights.Add(new("critical", "!", "\u067e\u0631\u0648\u0646\u062f\u0647 \u06af\u0645\u0631\u06a9\u06cc \u0646\u06cc\u0627\u0632\u0645\u0646\u062f \u0627\u0635\u0644\u0627\u062d \u0627\u0633\u062a",
                "\u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647\u200c\u0647\u0627\u06cc\u06cc \u0628\u0627 \u0648\u0636\u0639\u06cc\u062a \u0646\u06cc\u0627\u0632\u0645\u0646\u062f \u0627\u0635\u0644\u0627\u062d \u0648\u062c\u0648\u062f \u062f\u0627\u0631\u0646\u062f. \u0645\u0648\u0627\u0631\u062f \u0627\u0639\u0644\u0627\u0645\u200c\u0634\u062f\u0647 \u0631\u0627 \u0628\u0627 \u06af\u0645\u0631\u06a9 \u0648 \u06a9\u0627\u0631\u06af\u0632\u0627\u0631 \u0628\u0631\u0631\u0633\u06cc \u0648 \u0645\u062f\u0627\u0631\u06a9 \u0627\u0635\u0644\u0627\u062d\u06cc \u0631\u0627 \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.",
                $"{customsCorrections.Length} \u067e\u0631\u0648\u0646\u062f\u0647", "\u0628\u0631\u0631\u0633\u06cc \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647\u200c\u0647\u0627", "#export-customs-history"));
        }
        var incompleteShipments = shipments
            .Where(x => x.Status != ForeignExportShipmentStatus.Cancelled
                && (string.IsNullOrWhiteSpace(x.BillOfLadingNumber)
                    || string.IsNullOrWhiteSpace(x.ContainerNumber)))
            .ToArray();
        if (incompleteShipments.Length > 0)
        {
            insights.Add(new("warning", "!", "\u0645\u062f\u0627\u0631\u06a9 \u062d\u0645\u0644 \u0646\u0627\u0642\u0635 \u0627\u0633\u062a",
                "\u0628\u0631\u0627\u06cc \u0628\u0639\u0636\u06cc \u0645\u062d\u0645\u0648\u0644\u0647\u200c\u0647\u0627 \u0634\u0645\u0627\u0631\u0647 \u0628\u0627\u0631\u0646\u0627\u0645\u0647 \u06cc\u0627 \u0634\u0645\u0627\u0631\u0647 \u06a9\u0627\u0646\u062a\u06cc\u0646\u0631 \u062b\u0628\u062a \u0646\u0634\u062f\u0647 \u0627\u0633\u062a. \u067e\u06cc\u0634 \u0627\u0632 \u062a\u0623\u06cc\u06cc\u062f \u062d\u0645\u0644\u060c \u0627\u0637\u0644\u0627\u0639\u0627\u062a \u0633\u0646\u062f \u062d\u0645\u0644 \u0631\u0627 \u062a\u06a9\u0645\u06cc\u0644 \u06a9\u0646\u06cc\u062f.",
                $"{incompleteShipments.Length} \u0645\u062d\u0645\u0648\u0644\u0647", "\u062a\u06a9\u0645\u06cc\u0644 \u0645\u062f\u0627\u0631\u06a9 \u062d\u0645\u0644", "#export-shipments"));
        }

        var utcToday = (nowUtc ?? DateTime.UtcNow).Date;
        var delayedShipments = shipments
            .Where(x => x.EstimatedArrivalAtUtc.HasValue
                && x.EstimatedArrivalAtUtc.Value.Date < utcToday
                && x.Status is ForeignExportShipmentStatus.Dispatched or ForeignExportShipmentStatus.InTransit)
            .ToArray();
        if (delayedShipments.Length > 0)
        {
            insights.Add(new("critical", "!", "\u062a\u0623\u062e\u06cc\u0631 \u062f\u0631 \u0631\u0633\u06cc\u062f\u0646 \u0645\u062d\u0645\u0648\u0644\u0647",
                "\u062a\u0627\u0631\u06cc\u062e \u062a\u062e\u0645\u06cc\u0646\u06cc \u0631\u0633\u06cc\u062f\u0646 \u0628\u0631\u062e\u06cc \u0645\u062d\u0645\u0648\u0644\u0647\u200c\u0647\u0627 \u0633\u067e\u0631\u06cc \u0634\u062f\u0647\u060c \u0627\u0645\u0627 \u0647\u0646\u0648\u0632 \u062a\u062d\u0648\u06cc\u0644 \u0646\u0647\u0627\u06cc\u06cc \u062b\u0628\u062a \u0646\u0634\u062f\u0647 \u0627\u0633\u062a. \u0648\u0636\u0639\u06cc\u062a \u062d\u0627\u0645\u0644\u060c \u0645\u0633\u06cc\u0631 \u0648 \u0627\u0633\u0646\u0627\u062f \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.",
                $"{delayedShipments.Length} \u0645\u062d\u0645\u0648\u0644\u0647", "\u067e\u06cc\u06af\u06cc\u0631\u06cc \u0648\u0636\u0639\u06cc\u062a \u062d\u0645\u0644", "#export-shipments"));
        }
        var openFx = commitments
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active && x.RemainingAmount > 0m)
            .ToArray();
        if (openFx.Length > 0)
        {
            var balances = string.Join(" · ", openFx
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Key}: {g.Sum(x => x.RemainingAmount):N2}"));
            insights.Add(new("info", "FX", "\u0645\u0627\u0646\u062f\u0647 \u062a\u0639\u0647\u062f \u0627\u0631\u0632\u06cc \u0628\u0627\u0632 \u0627\u0633\u062a",
                "\u0628\u062e\u0634\u06cc \u0627\u0632 \u062a\u0639\u0647\u062f\u0627\u062a \u0627\u0631\u0632\u06cc \u0647\u0646\u0648\u0632 \u0628\u0647 \u062f\u0631\u06cc\u0627\u0641\u062a\u200c\u0647\u0627\u06cc \u062a\u062e\u0635\u06cc\u0635\u200c\u06cc\u0627\u0641\u062a\u0647 \u0645\u062a\u0635\u0644 \u0646\u0634\u062f\u0647 \u0627\u0633\u062a. \u0645\u0627\u0646\u062f\u0647 \u0631\u0627 \u0628\u0647 \u062a\u0641\u06a9\u06cc\u06a9 \u0627\u0631\u0632 \u067e\u06cc\u06af\u06cc\u0631\u06cc \u06a9\u0646\u06cc\u062f.",
                balances, "\u062a\u0637\u0628\u06cc\u0642 \u0648 \u062a\u062e\u0635\u06cc\u0635 \u062f\u0631\u06cc\u0627\u0641\u062a", "#foreign-exchange"));
        }

        var dueSoonFx = commitments
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active
                && x.RemainingAmount > 0m && x.DueDate.HasValue
                && x.DueDate.Value >= today && x.DueDate.Value <= today.AddDays(14))
            .ToArray();
        if (dueSoonFx.Length > 0)
        {
            var dueAmounts = string.Join(" | ", dueSoonFx
                .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Key}: {g.Sum(x => x.RemainingAmount):N2}"));
            insights.Add(new("warning", "!", "\u0633\u0631\u0631\u0633\u06cc\u062f \u062a\u0639\u0647\u062f \u0627\u0631\u0632\u06cc \u0646\u0632\u062f\u06cc\u06a9 \u0627\u0633\u062a",
                "\u0628\u0631\u0627\u06cc \u0628\u062e\u0634\u06cc \u0627\u0632 \u062a\u0639\u0647\u062f\u0627\u062a \u0627\u0631\u0632\u06cc \u0628\u0627 \u0645\u0627\u0646\u062f\u0647 \u0648\u0635\u0648\u0644\u060c \u06a9\u0645\u062a\u0631 \u0627\u0632 \u0686\u0647\u0627\u0631\u062f\u0647 \u0631\u0648\u0632 \u062a\u0627 \u0633\u0631\u0631\u0633\u06cc\u062f \u0645\u0627\u0646\u062f\u0647 \u0627\u0633\u062a. \u0628\u0631\u0646\u0627\u0645\u0647 \u0648\u0635\u0648\u0644 \u0648 \u062a\u062e\u0635\u06cc\u0635 \u0631\u0627 \u0627\u0645\u0631\u0648\u0632 \u062a\u062d\u062f\u06cc\u062f \u06a9\u0646\u06cc\u062f.",
                dueAmounts, "\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0631\u06cc\u0632\u06cc \u0648\u0635\u0648\u0644 \u0627\u0631\u0632", "#foreign-exchange"));
        }
        var inTransit = shipments.Count(x => x.Status is ForeignExportShipmentStatus.Dispatched
            or ForeignExportShipmentStatus.InTransit);
        if (inTransit > 0)
        {
            insights.Add(new("info", "↗", "\u0645\u062d\u0645\u0648\u0644\u0647\u200c\u0647\u0627\u06cc \u062f\u0631 \u0645\u0633\u06cc\u0631",
                "\u0686\u0646\u062f \u0645\u062d\u0645\u0648\u0644\u0647 \u062f\u0631 \u0648\u0636\u0639\u06cc\u062a \u0627\u0631\u0633\u0627\u0644 \u06cc\u0627 \u062d\u0645\u0644 \u0642\u0631\u0627\u0631 \u062f\u0627\u0631\u0646\u062f. \u062a\u0627\u0631\u06cc\u062e \u062d\u0631\u06a9\u062a \u0648 \u0631\u0633\u06cc\u062f\u0646\u060c \u0627\u0633\u0646\u0627\u062f \u062d\u0645\u0644 \u0648 \u0648\u0636\u0639\u06cc\u062a \u062a\u062d\u0648\u06cc\u0644 \u0631\u0627 \u067e\u06cc\u06af\u06cc\u0631\u06cc \u06a9\u0646\u06cc\u062f.",
                $"{inTransit} \u0645\u062d\u0645\u0648\u0644\u0647", "\u067e\u06cc\u06af\u06cc\u0631\u06cc \u0645\u062d\u0645\u0648\u0644\u0647\u200c\u0647\u0627", "#export-shipments"));
        }

        if (insights.Count == 0)
        {
            insights.Add(new("success", "✓", "\u067e\u0627\u06cc\u0634 \u0635\u0627\u062f\u0631\u0627\u062a \u0628\u062f\u0648\u0646 \u0647\u0634\u062f\u0627\u0631 \u0628\u062d\u0631\u0627\u0646\u06cc",
                "\u062f\u0631 \u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc \u062b\u0628\u062a\u200c\u0634\u062f\u0647\u060c \u0647\u0634\u062f\u0627\u0631 \u0633\u0631\u0631\u0633\u06cc\u062f\u060c \u0646\u0642\u0635 \u067e\u0631\u0648\u0646\u062f\u0647 \u06cc\u0627 \u0645\u063a\u0627\u06cc\u0631\u062a \u0641\u0639\u0627\u0644 \u0634\u0646\u0627\u0633\u0627\u06cc\u06cc \u0646\u0634\u062f. \u0628\u0627 \u062b\u0628\u062a \u0627\u0637\u0644\u0627\u0639\u0627\u062a \u062c\u062f\u06cc\u062f\u060c \u062a\u062d\u0644\u06cc\u0644 \u062f\u0648\u0628\u0627\u0631\u0647 \u0645\u062d\u0627\u0633\u0628\u0647 \u0645\u06cc\u200c\u0634\u0648\u062f.",
                "\u067e\u0627\u06cc\u0634 \u067e\u0631\u0648\u0646\u062f\u0647\u200c\u0647\u0627\u06cc \u0635\u0627\u062f\u0631\u0627\u062a\u06cc", "\u067e\u0627\u06cc\u0634 \u067e\u0631\u0648\u0646\u062f\u0647\u200c\u0647\u0627\u06cc \u0635\u0627\u062f\u0631\u0627\u062a\u06cc", "#export-customs"));
        }

        return insights;
    }
}
