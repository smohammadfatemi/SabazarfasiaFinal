using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record QualityInsight(
    string Severity,
    string Title,
    string Description,
    string Metric,
    string Action,
    string Target,
    string Icon);

public static class ControlledDocumentIntelligenceService
{
    public static IReadOnlyList<QualityInsight> Analyze(
        IReadOnlyCollection<ControlledDocument> documents,
        IReadOnlyCollection<DocumentChangeRequest> changeRequests,
        DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var insights = new List<QualityInsight>();
        var pending = documents.Where(x => x.Status == "PendingApproval").ToArray();
        var overdue = pending.Where(x => x.UploadedAtUtc <= now.AddDays(-7)).ToArray();

        if (overdue.Length > 0)
            insights.Add(new("critical",
                "\u062a\u0623\u062e\u06cc\u0631 \u062f\u0631 \u062a\u0623\u06cc\u06cc\u062f \u0627\u0633\u0646\u0627\u062f",
                "\u0628\u0631\u062e\u06cc \u0627\u0633\u0646\u0627\u062f \u0628\u06cc\u0634 \u0627\u0632 \u0647\u0641\u062a \u0631\u0648\u0632 \u062f\u0631 \u0627\u0646\u062a\u0638\u0627\u0631 \u062a\u0623\u06cc\u06cc\u062f \u0645\u0627\u0646\u062f\u0647\u200c\u0627\u0646\u062f. \u0645\u0633\u0626\u0648\u0644 \u06a9\u0646\u062a\u0631\u0644 \u0628\u0627\u06cc\u062f \u0645\u062d\u062a\u0648\u0627\u060c \u0646\u0633\u062e\u0647 \u0648 \u0627\u062b\u0631 \u062a\u063a\u06cc\u06cc\u0631 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u0648 \u062a\u0635\u0645\u06cc\u0645 \u0631\u0627 \u062b\u0628\u062a \u06a9\u0646\u062f.",
                $"{overdue.Length} \u0633\u0646\u062f \u0645\u0639\u0648\u0642",
                "\u0628\u0631\u0631\u0633\u06cc \u0648 \u062a\u0623\u06cc\u06cc\u062f", "#catalog", "⌛"));
        else if (pending.Length > 0)
            insights.Add(new("warning",
                "\u0627\u0633\u0646\u0627\u062f \u062f\u0631 \u0627\u0646\u062a\u0638\u0627\u0631 \u062a\u0623\u06cc\u06cc\u062f",
                "\u0646\u0633\u062e\u0647\u200c\u0647\u0627\u06cc \u062c\u062f\u06cc\u062f \u0647\u0646\u0648\u0632 \u0645\u0646\u062a\u0634\u0631 \u0646\u0634\u062f\u0647\u200c\u0627\u0646\u062f. \u0642\u0628\u0644 \u0627\u0632 \u0627\u0633\u062a\u0641\u0627\u062f\u0647 \u0633\u0627\u0632\u0645\u0627\u0646\u06cc\u060c \u0645\u0633\u06cc\u0631 \u062a\u0623\u06cc\u06cc\u062f \u0631\u0627 \u062a\u06a9\u0645\u06cc\u0644 \u06a9\u0646\u06cc\u062f.",
                $"{pending.Length} \u0633\u0646\u062f",
                "\u0631\u0641\u062a\u0646 \u0628\u0647 \u0641\u0647\u0631\u0633\u062a", "#catalog", "◉"));

        var openChanges = changeRequests
            .Where(x => x.Status is "PendingApproval" or "ApprovedForRevision" or "RevisionSubmitted")
            .ToArray();
        var stalledChanges = openChanges.Where(x => x.RequestedAtUtc <= now.AddDays(-7)).ToArray();
        if (stalledChanges.Length > 0)
            insights.Add(new("warning",
                "\u0628\u0627\u0632\u0646\u06af\u0631\u06cc \u0628\u0644\u0627\u062a\u06a9\u0644\u06cc\u0641",
                "\u062f\u0631\u062e\u0648\u0627\u0633\u062a\u200c\u0647\u0627\u06cc \u062a\u063a\u06cc\u06cc\u0631 \u0628\u06cc\u0634 \u0627\u0632 \u0647\u0641\u062a \u0631\u0648\u0632 \u0628\u062f\u0648\u0646 \u0628\u0633\u062a\u0646 \u0686\u0631\u062e\u0647 \u0645\u0627\u0646\u062f\u0647\u200c\u0627\u0646\u062f. \u0645\u0633\u0626\u0648\u0644 \u0648 \u0645\u0647\u0644\u062a \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f.",
                $"{stalledChanges.Length} \u062f\u0631\u062e\u0648\u0627\u0633\u062a",
                "\u067e\u06cc\u06af\u06cc\u0631\u06cc \u062f\u0631\u062e\u0648\u0627\u0633\u062a\u200c\u0647\u0627", "#change-requests", "↻"));

        var invalidFiles = documents.Where(x => x.FileSize <= 0 || x.Sha256.Length != 64 || string.IsNullOrWhiteSpace(x.StoredFileName)).ToArray();
        if (invalidFiles.Length > 0)
            insights.Add(new("critical",
                "\u0646\u0642\u0635 \u0634\u0627\u062e\u0635 \u0635\u062d\u062a \u0641\u0627\u06cc\u0644",
                "\u0647\u0634 \u06cc\u0627 \u0645\u0634\u062e\u0635\u0627\u062a \u0630\u062e\u06cc\u0631\u0647\u200c\u0633\u0627\u0632\u06cc \u0628\u0631\u062e\u06cc \u0627\u0633\u0646\u0627\u062f \u0646\u0627\u0642\u0635 \u0627\u0633\u062a. \u067e\u06cc\u0634 \u0627\u0632 \u0627\u0633\u062a\u0646\u0627\u062f \u0628\u0647 \u0646\u0633\u062e\u0647\u060c \u0641\u0627\u06cc\u0644 \u0627\u0635\u0644\u06cc \u0648 \u0647\u0634 \u0631\u0627 \u062a\u0637\u0628\u06cc\u0642 \u062f\u0647\u06cc\u062f.",
                $"{invalidFiles.Length} \u0641\u0627\u06cc\u0644",
                "\u0628\u0631\u0631\u0633\u06cc \u0641\u0627\u06cc\u0644\u200c\u0647\u0627", "#catalog", "⚠"));

        if (insights.Count == 0)
            insights.Add(new("success",
                "\u06a9\u0646\u062a\u0631\u0644 \u0645\u0633\u062a\u0646\u062f\u0627\u062a \u062f\u0631 \u0648\u0636\u0639\u06cc\u062a \u0639\u0627\u062f\u06cc",
                "\u062f\u0631 \u062f\u0627\u062f\u0647\u200c\u0647\u0627\u06cc \u0642\u0627\u0628\u0644 \u0645\u0634\u0627\u0647\u062f\u0647\u060c \u0645\u0648\u0631\u062f \u0645\u0639\u0648\u0642 \u06cc\u0627 \u0646\u0642\u0635 \u0634\u0627\u062e\u0635 \u0635\u062d\u062a \u0634\u0646\u0627\u0633\u0627\u06cc\u06cc \u0646\u0634\u062f. \u0628\u0627 \u0647\u0631 \u062a\u063a\u06cc\u06cc\u0631\u060c \u0627\u06cc\u0646 \u067e\u0627\u06cc\u0634 \u062f\u0648\u0628\u0627\u0631\u0647 \u0645\u062d\u0627\u0633\u0628\u0647 \u0645\u06cc\u200c\u0634\u0648\u062f.",
                "\u067e\u0627\u06cc\u0634 \u0645\u0633\u062a\u0645\u0631",
                "\u0645\u0634\u0627\u0647\u062f\u0647 \u0627\u0633\u0646\u0627\u062f", "#catalog", "✓"));

        return insights;
    }
}
