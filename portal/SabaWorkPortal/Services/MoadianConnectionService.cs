using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TaxCollectData.Library.Factories;
using TaxCollectData.Library.Models;
using TaxCollectData.Library.Properties;
using TaxCollectData.Library.Providers;

namespace SabaWorkPortal.Services;

public sealed class MoadianOptions
{
    public string BaseUrl { get; set; } = "https://tp.tax.gov.ir/requestsmanager";
    public string MemoryId { get; set; } = "";
    public string SellerEconomicCode { get; set; } = "";
    public int InvoiceType { get; set; } = 1;
    public int InvoicePattern { get; set; } = 1;
    public string CertificateThumbprint { get; set; } = "";
    public string CertificateStoreName { get; set; } = "My";
    public StoreLocation CertificateStoreLocation { get; set; } = StoreLocation.LocalMachine;
}

public sealed record MoadianConnectionResult(
    bool IsReachable,
    bool IsAuthenticated,
    string Message,
    DateTimeOffset? NonceExpiresAtUtc,
    DateTimeOffset? ServerTimeUtc,
    int? PublicKeyCount);

public interface IMoadianConnectionService
{
    Task<MoadianConnectionResult> TestConnectionAsync(CancellationToken cancellationToken = default);
    Task<MoadianConnectionResult> TestAuthenticatedConnectionAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Secure connection diagnostics for the Iranian Taxpayer System API v2.
/// Certificate private keys are read from the Windows certificate store and never copied to configuration or database.
/// </summary>
public sealed class MoadianConnectionService(
    HttpClient httpClient,
    IOptions<MoadianOptions> options) : IMoadianConnectionService
{
    private readonly MoadianOptions _options = options.Value;

    public async Task<MoadianConnectionResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var baseUri = ValidateBaseUri();
        using var response = await httpClient.GetAsync(
            new Uri(baseUri, "api/v2/nonce"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            return new MoadianConnectionResult(
                false, false,
                $"درخواست دریافت nonce با کد HTTP {(int)response.StatusCode} ناموفق بود.",
                null, null, null);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var nonce = json.RootElement.TryGetProperty("nonce", out var nonceValue) ? nonceValue.GetString() : null;
        var expiry = json.RootElement.TryGetProperty("expDate", out var expiryValue) ? expiryValue.GetString() : null;
        if (string.IsNullOrWhiteSpace(nonce) ||
            !DateTimeOffset.TryParse(expiry, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiresAt))
            return new MoadianConnectionResult(
                false, false,
                "پاسخ سرور مالیاتی دریافت شد، اما ساختار nonce معتبر نیست.",
                null, null, null);

        return new MoadianConnectionResult(
            true, false,
            "ارتباط HTTPS با درگاه سامانه مؤدیان برقرار است؛ احراز هویت گواهی هنوز بررسی نشده است.",
            expiresAt.ToUniversalTime(), null, null);
    }

    public async Task<MoadianConnectionResult> TestAuthenticatedConnectionAsync(CancellationToken cancellationToken = default)
    {
        var probe = await TestConnectionAsync(cancellationToken);
        if (!probe.IsReachable)
            return probe;

        if (string.IsNullOrWhiteSpace(_options.MemoryId))
            return probe with { Message = "ارتباط شبکه برقرار است؛ شناسه حافظه مالیاتی در تنظیمات سرور ثبت نشده است." };

        if (string.IsNullOrWhiteSpace(_options.CertificateThumbprint))
            return probe with { Message = "ارتباط شبکه برقرار است؛ اثرانگشت گواهی امضای مالیاتی در تنظیمات سرور ثبت نشده است." };

        using var certificate = LoadCertificate();
        using var rsa = certificate.GetRSAPrivateKey();
        if (rsa is null)
            return probe with { Message = "گواهی انتخاب‌شده کلید خصوصی RSA قابل استفاده ندارد." };

        var taxProperties = new TaxProperties(_options.MemoryId.Trim());
        var urlProperties = new DefaultUrlProperties(ValidateBaseUri().ToString().TrimEnd('/'));
        var headerProperties = new DefaultHttpHeadersProperties();
        var apiFactory = new TaxApiFactory(taxProperties, urlProperties, headerProperties);
        var signatory = new SignatoryFactory(new CurrentDateProvider()).Create(rsa, certificate);
        var publicApi = apiFactory.CreatePublicApi(signatory);

        try
        {
            var serverInfo = await publicApi.GetServerInformationAsync().WaitAsync(cancellationToken);
            var serverTime = serverInfo.ServerTime > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(serverInfo.ServerTime)
                : (DateTimeOffset?)null;
            var keyCount = serverInfo.PublicKeys?.Count ?? 0;

            return new MoadianConnectionResult(
                true, true,
                "احراز هویت گواهی انجام شد و اطلاعات سرور مالیاتی دریافت شد.",
                probe.NonceExpiresAtUtc,
                serverTime,
                keyCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return probe with
            {
                Message = $"ارتباط شبکه برقرار است، اما احراز هویت یا دریافت اطلاعات سرور ناموفق بود: {ex.GetBaseException().Message}"
            };
        }
    }

    private Uri ValidateBaseUri()
    {
        if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, "tp.tax.gov.ir", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("نشانی سامانه مؤدیان باید HTTPS و روی میزبان رسمی tp.tax.gov.ir باشد.");

        return new Uri(uri.ToString().TrimEnd('/') + "/", UriKind.Absolute);
    }

    private X509Certificate2 LoadCertificate()
    {
        var thumbprint = new string(_options.CertificateThumbprint.Where(Uri.IsHexDigit).ToArray());
        if (thumbprint.Length < 40)
            throw new InvalidOperationException("اثر انگشت گواهی مالیاتی معتبر نیست.");

        using var store = new X509Store(_options.CertificateStoreName, _options.CertificateStoreLocation);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var matches = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, validOnly: true)
            .OfType<X509Certificate2>()
            .Where(x => x.HasPrivateKey)
            .ToArray();

        return matches.Length switch
        {
            1 => new X509Certificate2(matches[0]),
            0 => throw new InvalidOperationException("گواهی معتبر دارای کلید خصوصی در مخزن ویندوز پیدا نشد."),
            _ => throw new InvalidOperationException("چند گواهی با اثر انگشت یکسان پیدا شد؛ مخزن گواهی باید بررسی شود.")
        };
    }
}
