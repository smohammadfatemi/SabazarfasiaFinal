using System.Text.Json;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Forms;

public sealed record ReferenceQuarantineItem(
    string DisplayTitle, string Category, string OriginalFileName, string Reason, string Format);

public sealed partial class IndexModel
{
    private readonly HashSet<string> _publicReferenceHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _quarantinedReferenceHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _referenceDisplayTitles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _referenceCategories = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<ReferenceQuarantineItem> QuarantinedReferenceItems { get; private set; } = [];
    public int ReferenceManifestCount { get; private set; }
    public int PublicReferenceCount { get; private set; }
    public int QuarantinedReferenceCount { get; private set; }

    public bool IsPublicReference(ControlledDocument document) => _publicReferenceHashes.Contains(document.Sha256);
    public bool IsQuarantinedReference(ControlledDocument document) => _quarantinedReferenceHashes.Contains(document.Sha256);

    public string DisplayTitle(ControlledDocument document) =>
        _referenceDisplayTitles.TryGetValue(document.Sha256, out var title) && !string.IsNullOrWhiteSpace(title)
            ? title : document.Title;

    public string CategoryName(ControlledDocument document) =>
        _referenceCategories.TryGetValue(document.Sha256, out var category) && !string.IsNullOrWhiteSpace(category)
            ? category : TypeFallback(document.DocumentType);

    public string FormatName(ControlledDocument document) =>
        Path.GetExtension(document.OriginalFileName).ToLowerInvariant() switch
        {
            ".pdf" => "نسخه PDF",
            ".doc" or ".docx" => "نسخه قابل ویرایش Word",
            ".xls" or ".xlsx" => "فایل Excel",
            _ => "فایل سند"
        };

    private static string TypeFallback(string type) => type switch
    {
        "Form" => "فرم‌های سازمانی",
        "Procedure" => "روش‌های اجرایی",
        "WorkInstruction" => "دستورالعمل‌های کاری",
        "Regulation" => "آیین‌نامه‌ها و ساختار سازمانی",
        "Policy" => "خط‌مشی‌ها",
        _ => "اسناد سازمانی"
    };

    private async Task LoadPublicReferenceFileNamesAsync(CancellationToken ct)
    {
        _publicReferenceHashes.Clear();
        _quarantinedReferenceHashes.Clear();
        _referenceDisplayTitles.Clear();
        _referenceCategories.Clear();
        QuarantinedReferenceItems = [];
        ReferenceManifestCount = PublicReferenceCount = QuarantinedReferenceCount = 0;

        var manifestPath = Path.Combine(PortalPersistentStorage.Root, "ReferenceForms", "IMS", "manifest.json");
        if (!System.IO.File.Exists(manifestPath)) return;

        try
        {
            await using var stream = System.IO.File.OpenRead(manifestPath);
            using var manifest = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (manifest.RootElement.ValueKind != JsonValueKind.Array) return;

            var quarantine = new List<ReferenceQuarantineItem>();
            foreach (var item in manifest.RootElement.EnumerateArray())
            {
                ReferenceManifestCount++;
                var hash = item.TryGetProperty("Sha256", out var hashValue) && hashValue.ValueKind == JsonValueKind.String
                    ? hashValue.GetString() : null;
                if (string.IsNullOrWhiteSpace(hash)) continue;

                if (item.TryGetProperty("PreviousSha256", out var previousHashValue)
                    && previousHashValue.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(previousHashValue.GetString()))
                    _quarantinedReferenceHashes.Add(previousHashValue.GetString()!);

                var displayTitle = item.TryGetProperty("DisplayTitle", out var titleValue) && titleValue.ValueKind == JsonValueKind.String
                    ? titleValue.GetString() ?? "" : "";
                var category = item.TryGetProperty("Category", out var categoryValue) && categoryValue.ValueKind == JsonValueKind.String
                    ? categoryValue.GetString() ?? "" : "";
                var originalFileName = item.TryGetProperty("OriginalFileName", out var fileValue) && fileValue.ValueKind == JsonValueKind.String
                    ? fileValue.GetString() ?? "" : "";
                var imported = item.TryGetProperty("Imported", out var importedValue)
                    && importedValue.ValueKind == JsonValueKind.True;
                var companySpecific = item.TryGetProperty("PossibleCompanyName", out var companyValue)
                    && companyValue.ValueKind == JsonValueKind.True;

                if (!string.IsNullOrWhiteSpace(displayTitle))
                    _referenceDisplayTitles[hash] = displayTitle;
                if (!string.IsNullOrWhiteSpace(category))
                    _referenceCategories[hash] = category;

                if (imported && !companySpecific)
                {
                    _publicReferenceHashes.Add(hash);
                    PublicReferenceCount++;
                }
                else
                {
                    _quarantinedReferenceHashes.Add(hash);
                    var reason = item.TryGetProperty("ExcludedReason", out var reasonValue) && reasonValue.ValueKind == JsonValueKind.String
                        ? reasonValue.GetString() ?? "نیازمند بازبینی محتوای سند" : "نیازمند بازبینی محتوای سند";
                    var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
                    var format = extension switch
                    {
                        ".pdf" => "PDF",
                        ".doc" or ".docx" => "Word",
                        ".xls" or ".xlsx" => "Excel",
                        _ => "سند"
                    };
                    quarantine.Add(new ReferenceQuarantineItem(
                        string.IsNullOrWhiteSpace(displayTitle) ? Path.GetFileNameWithoutExtension(originalFileName) : displayTitle,
                        category, originalFileName, reason, format));
                }
            }

            QuarantinedReferenceItems = quarantine;
            QuarantinedReferenceCount = quarantine.Count;
        }
        catch (JsonException)
        {
            _publicReferenceHashes.Clear();
            _quarantinedReferenceHashes.Clear();
            _referenceDisplayTitles.Clear();
            _referenceCategories.Clear();
            QuarantinedReferenceItems = [];
            ReferenceManifestCount = PublicReferenceCount = QuarantinedReferenceCount = 0;
        }
        catch (IOException)
        {
            _publicReferenceHashes.Clear();
            _quarantinedReferenceHashes.Clear();
            _referenceDisplayTitles.Clear();
            _referenceCategories.Clear();
            QuarantinedReferenceItems = [];
            ReferenceManifestCount = PublicReferenceCount = QuarantinedReferenceCount = 0;
        }
    }
}
