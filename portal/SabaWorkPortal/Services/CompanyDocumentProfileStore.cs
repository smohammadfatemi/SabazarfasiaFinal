using System.Text.Json;

namespace SabaWorkPortal.Services;

public sealed class CompanyDocumentProfile
{
    public string SellerName { get; set; } = "";
    public string SellerAddress { get; set; } = "";
    public string SellerPhone { get; set; } = "";
    public string SellerEmail { get; set; } = "";
    public string SellerWebsite { get; set; } = "";
    public string BankName { get; set; } = "";
    public string AccountHolder { get; set; } = "";
    public string BankAccount { get; set; } = "";
    public string PlaceOfSigning { get; set; } = "";
    public string AcceptanceTerms { get; set; } = "";
    public bool PromotionEnabled { get; set; }
    public string PromotionTitle { get; set; } = "";
    public string PromotionMessage { get; set; } = "";
    public string PromotionLink { get; set; } = "";
    public string PromotionLinkText { get; set; } = "";
}

public static class CompanyDocumentProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        MaxDepth = 8
    };

    private static string ProfileDirectory(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "Branding", companyId.ToString());

    private static string ProfilePath(int companyId) => Path.Combine(ProfileDirectory(companyId), "document-profile.json");

    public static async Task<CompanyDocumentProfile> LoadAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (companyId <= 0) return new CompanyDocumentProfile();
        var path = ProfilePath(companyId);
        if (!File.Exists(path)) return new CompanyDocumentProfile();
        var info = new FileInfo(path);
        if (info.Length is <= 0 or > 32 * 1024) return new CompanyDocumentProfile();
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
            return await JsonSerializer.DeserializeAsync<CompanyDocumentProfile>(stream, JsonOptions, cancellationToken)
                ?? new CompanyDocumentProfile();
        }
        catch (JsonException)
        {
            return new CompanyDocumentProfile();
        }
    }

    public static async Task SaveAsync(int companyId, CompanyDocumentProfile profile, CancellationToken cancellationToken = default)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        var directory = ProfileDirectory(companyId);
        Directory.CreateDirectory(directory);
        var path = ProfilePath(companyId);
        EnsureNotReparsePoint(directory);
        EnsureNotReparsePoint(path);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true))
            {
                await JsonSerializer.SerializeAsync(stream, profile, JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void EnsureNotReparsePoint(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Company document profile storage cannot contain symbolic links or reparse points.");
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }
}
