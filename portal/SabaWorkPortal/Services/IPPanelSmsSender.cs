using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SabaWorkPortal.Services;

/// <summary>IPPanel Edge API sender. Secrets and message contents are never logged.</summary>
public sealed class IPPanelSmsSender(
    HttpClient http,
    IOptions<IPPanelSmsOptions> configured,
    ILogger<IPPanelSmsSender> logger) : ISmsSender
{
    private readonly IPPanelSmsOptions options = configured.Value;

    public async Task SendAsync(string mobile, string message, CancellationToken cancellationToken = default)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("SMS delivery skipped because the IPPanel gateway is disabled.");
            return;
        }
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.SenderNumber))
            throw new InvalidOperationException("تنظیمات محرمانه یا شماره ارسال پیامک کامل نیست.");

        var recipient = NormalizeIranianMobile(mobile);
        var endpoint = new Uri(new Uri(options.BaseUrl.TrimEnd('/') + "/"), "api/send");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("Authorization", options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            sending_type = "webservice",
            from_number = options.SenderNumber,
            message,
            @params = new { recipients = new[] { recipient } }
        });

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("IPPanel SMS request failed with HTTP status {StatusCode}.", (int)response.StatusCode);
            throw new HttpRequestException("ارسال پیامک از طریق درگاه ناموفق بود.", null, response.StatusCode);
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var success = document.RootElement.TryGetProperty("meta", out var meta)
                && meta.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.True;
            if (!success)
            {
                logger.LogError("IPPanel SMS gateway returned an unsuccessful API status.");
                throw new HttpRequestException("درگاه پیامک درخواست را تأیید نکرد.");
            }
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "IPPanel SMS gateway returned an invalid response.");
            throw new HttpRequestException("پاسخ درگاه پیامک قابل پردازش نبود.", ex);
        }
    }

    private static string NormalizeIranianMobile(string mobile)
    {
        var value = (mobile ?? "").Trim()
            .Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4')
            .Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
            .Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4')
            .Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        value = new string(value.Where(char.IsDigit).ToArray());
        if (value.StartsWith("0098")) value = value[2..];
        if (value.StartsWith("98") && value.Length == 12) value = "0" + value[2..];
        if (value.StartsWith("9") && value.Length == 10) value = "0" + value;
        if (value.Length != 11 || !value.StartsWith("09") || !value.All(char.IsDigit))
            throw new ArgumentException("شماره موبایل ایران معتبر نیست.", nameof(mobile));
        return "+98" + value[1..];
    }
}
