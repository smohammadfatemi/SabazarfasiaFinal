using System.Text.Json;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Forms;

public sealed partial class IndexModel
{
    private readonly HashSet<string> _publicReferenceFileNames = new(StringComparer.OrdinalIgnoreCase);

    public bool IsPublicReference(ControlledDocument document) =>
        _publicReferenceFileNames.Contains(document.OriginalFileName);

    private async Task LoadPublicReferenceFileNamesAsync(CancellationToken ct)
    {
        _publicReferenceFileNames.Clear();
        var manifestPath = Path.Combine(PortalPersistentStorage.Root, "ReferenceForms", "IMS", "manifest.json");
        if (!System.IO.File.Exists(manifestPath)) return;

        try
        {
            await using var stream = System.IO.File.OpenRead(manifestPath);
            using var manifest = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (manifest.RootElement.ValueKind != JsonValueKind.Array) return;

            foreach (var item in manifest.RootElement.EnumerateArray())
            {
                var imported = item.TryGetProperty("Imported", out var importedValue)
                    && importedValue.ValueKind == JsonValueKind.True;
                var companySpecific = item.TryGetProperty("PossibleCompanyName", out var companyValue)
                    && companyValue.ValueKind == JsonValueKind.True;
                if (!imported || companySpecific) continue;

                if (item.TryGetProperty("OriginalFileName", out var fileValue)
                    && fileValue.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(fileValue.GetString()))
                    _publicReferenceFileNames.Add(fileValue.GetString()!);
            }
        }
        catch (JsonException)
        {
            _publicReferenceFileNames.Clear();
        }
        catch (IOException)
        {
            _publicReferenceFileNames.Clear();
        }
    }
}