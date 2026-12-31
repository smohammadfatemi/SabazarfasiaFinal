using System.Text.Json;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Forms;

public sealed partial class IndexModel
{
    // Match the exact imported file content, not only its filename, to prevent cross-tenant name collisions.
    private readonly HashSet<string> _publicReferenceHashes = new(StringComparer.OrdinalIgnoreCase);

    public bool IsPublicReference(ControlledDocument document) =>
        _publicReferenceHashes.Contains(document.Sha256);

    private async Task LoadPublicReferenceFileNamesAsync(CancellationToken ct)
    {
        _publicReferenceHashes.Clear();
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

                if (item.TryGetProperty("Sha256", out var hashValue)
                    && hashValue.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(hashValue.GetString()))
                    _publicReferenceHashes.Add(hashValue.GetString()!);
            }
        }
        catch (JsonException)
        {
            _publicReferenceHashes.Clear();
        }
        catch (IOException)
        {
            _publicReferenceHashes.Clear();
        }
    }
}