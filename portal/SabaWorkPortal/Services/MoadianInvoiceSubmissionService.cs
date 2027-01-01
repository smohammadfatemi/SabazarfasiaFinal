using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;
using TaxCollectData.Library.Abstraction.Clients;
using TaxCollectData.Library.Dto;
using TaxCollectData.Library.Factories;
using TaxCollectData.Library.Models;
using TaxCollectData.Library.Properties;
using TaxCollectData.Library.Providers;

namespace SabaWorkPortal.Services;

public sealed record MoadianInvoiceSubmissionResult(
    string TaxId,
    string? Uid,
    string? ReferenceNumber,
    string? ResponseData);

public sealed record MoadianInvoiceStatusResult(
    string TaxId,
    string? InvoiceStatus,
    string? Article6Status,
    string? Error);

public interface IMoadianInvoiceSubmissionService
{
    Task<IReadOnlyList<MoadianInvoiceSubmissionResult>> SendAsync(
        IReadOnlyList<InvoiceDto> invoices,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MoadianInvoiceStatusResult>> InquiryInvoiceStatusAsync(
        IReadOnlyList<string> taxIds,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Signed taxpayer API v2 client. The private key is read only from the configured
/// Windows certificate store and is never copied to the database or appsettings.
/// </summary>
public sealed class MoadianInvoiceSubmissionService(
    IOptions<MoadianOptions> options) : IMoadianInvoiceSubmissionService
{
    private const int MaximumBatchSize = 1000;
    private readonly MoadianOptions _options = options.Value;

    public async Task<IReadOnlyList<MoadianInvoiceSubmissionResult>> SendAsync(
        IReadOnlyList<InvoiceDto> invoices,
        CancellationToken cancellationToken = default)
    {
        ValidateInvoices(invoices);
        var result = await WithAuthenticatedApiAsync(
            (api, ct) => api.SendInvoicesAsync(invoices.ToList()).WaitAsync(ct),
            cancellationToken);

        return result.Select(item => new MoadianInvoiceSubmissionResult(
            item.TaxId ?? string.Empty,
            item.Uid,
            item.ReferenceNumber,
            item.Data)).ToArray();
    }

    public async Task<IReadOnlyList<MoadianInvoiceStatusResult>> InquiryInvoiceStatusAsync(
        IReadOnlyList<string> taxIds,
        CancellationToken cancellationToken = default)
    {
        if (taxIds is null || taxIds.Count == 0)
            throw new ArgumentException("حداقل یک شناسه مالیاتی برای استعلام لازم است.", nameof(taxIds));

        var normalized = taxIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (normalized.Count == 0 || normalized.Count > MaximumBatchSize)
            throw new ArgumentException("تعداد شناسه‌های مالیاتی برای استعلام معتبر نیست.", nameof(taxIds));

        var result = await WithAuthenticatedApiAsync(
            (api, ct) => api.InquiryInvoiceStatusAsync(normalized).WaitAsync(ct),
            cancellationToken);

        return result.Select(item => new MoadianInvoiceStatusResult(
            item.TaxId ?? string.Empty,
            item.InvoiceStatus,
            item.Article6Status,
            item.Error)).ToArray();
    }

    private async Task<T> WithAuthenticatedApiAsync<T>(
        Func<ITaxApi, CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        var baseUri = ValidateConfiguration();

        using var certificate = LoadCertificate();
        using var rsa = certificate.GetRSAPrivateKey();
        if (rsa is null)
            throw new InvalidOperationException("گواهی مالیاتی انتخاب‌شده کلید خصوصی RSA قابل استفاده ندارد.");

        var taxProperties = new TaxProperties(_options.MemoryId.Trim());
        var urlProperties = new DefaultUrlProperties(baseUri.ToString().TrimEnd('/'));
        var headersProperties = new DefaultHttpHeadersProperties();
        var apiFactory = new TaxApiFactory(taxProperties, urlProperties, headersProperties);
        var signatory = new SignatoryFactory(new CurrentDateProvider()).Create(rsa, certificate);
        var publicApi = apiFactory.CreatePublicApi(signatory);

        // The SDK obtains INTA's current public encryption keys before constructing JWE.
        var encryptor = new EncryptorFactory().Create(publicApi);
        var taxApi = apiFactory.CreateApi(signatory, encryptor);
        return await action(taxApi, cancellationToken);
    }

    private Uri ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.MemoryId))
            throw new InvalidOperationException("شناسه حافظه مالیاتی در تنظیمات سامانه ثبت نشده است.");

        var thumbprint = new string((_options.CertificateThumbprint ?? string.Empty)
            .Where(Uri.IsHexDigit).ToArray());
        if (thumbprint.Length != 40)
            throw new InvalidOperationException("اثر انگشت گواهی امضای معتبر باید ۴۰ رقم شانزده‌شانزدهی باشد.");

        if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, "tp.tax.gov.ir", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("نشانی سرویس باید HTTPS و متعلق به tp.tax.gov.ir باشد.");

        if (!IsIranianEconomicCode(_options.SellerEconomicCode))
            throw new InvalidOperationException("شماره اقتصادی فروشنده در تنظیمات سامانه مؤدیان ثبت نشده یا معتبر نیست.");

        return new Uri(uri.ToString().TrimEnd('/') + "/", UriKind.Absolute);
    }

    internal static bool IsIranianEconomicCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(ch => ch < '0' || ch > '9'))
            return false;
        return value.Length is 11 or 14;
    }

    private X509Certificate2 LoadCertificate()
    {
        var thumbprint = new string(_options.CertificateThumbprint
            .Where(Uri.IsHexDigit).ToArray());

        using var store = new X509Store(
            _options.CertificateStoreName,
            _options.CertificateStoreLocation);

        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var matches = store.Certificates
            .Find(X509FindType.FindByThumbprint, thumbprint, validOnly: true)
            .OfType<X509Certificate2>()
            .Where(item => item.HasPrivateKey)
            .ToArray();

        return matches.Length switch
        {
            1 => new X509Certificate2(matches[0]),
            0 => throw new InvalidOperationException(
                "گواهی معتبر دارای کلید خصوصی در مخزن گواهی ویندوز پیدا نشد."),
            _ => throw new InvalidOperationException(
                "بیش از یک گواهی منطبق پیدا شد؛ اثر انگشت گواهی باید یکتا باشد.")
        };
    }

    private static void ValidateInvoices(IReadOnlyList<InvoiceDto>? invoices)
    {
        if (invoices is null || invoices.Count == 0)
            throw new ArgumentException("حداقل یک صورتحساب برای ارسال لازم است.", nameof(invoices));

        if (invoices.Count > MaximumBatchSize)
            throw new ArgumentException(
                $"هر درخواست حداکثر می‌تواند {MaximumBatchSize} صورتحساب داشته باشد.",
                nameof(invoices));

        var duplicateTaxId = invoices
            .Where(invoice => invoice?.Header is not null && !string.IsNullOrWhiteSpace(invoice.Header.taxid))
            .GroupBy(invoice => invoice!.Header!.taxid, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateTaxId is not null)
            throw new ArgumentException("شناسه مالیاتی تکراری در یک دسته ارسال وجود دارد.", nameof(invoices));

        for (var index = 0; index < invoices.Count; index++)
        {
            var invoice = invoices[index];
            if (invoice?.Header is null)
                throw new ArgumentException($"سربرگ صورتحساب شماره {index + 1} موجود نیست.", nameof(invoices));

            if (string.IsNullOrWhiteSpace(invoice.Header.taxid))
                throw new ArgumentException($"شناسه مالیاتی صورتحساب شماره {index + 1} تعیین نشده است.", nameof(invoices));

            if (invoice.Header.indatim <= 0)
                throw new ArgumentException($"زمان صدور صورتحساب شماره {index + 1} معتبر نیست.", nameof(invoices));

            if (invoice.Body is null || invoice.Body.Count == 0)
                throw new ArgumentException($"صورتحساب شماره {index + 1} فاقد ردیف کالا یا خدمت است.", nameof(invoices));

            if (invoice.Body.Any(line =>
                line is null ||
                string.IsNullOrWhiteSpace(line.sstid) ||
                line.sstid.Length != 13 ||
                line.sstid.Any(ch => ch < '0' || ch > '9')))
                throw new ArgumentException(
                    $"شناسه استاندارد ۱۳ رقمی کالا/خدمت در صورتحساب شماره {index + 1} ناقص است.",
                    nameof(invoices));
        }
    }
}
