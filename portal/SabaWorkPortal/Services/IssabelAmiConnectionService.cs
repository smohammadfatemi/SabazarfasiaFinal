using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using Microsoft.Extensions.Options;

namespace SabaWorkPortal.Services;

public sealed record IssabelAmiConnectionResult(bool Succeeded, string Message);

/// <summary>
/// Performs an explicit, read-only AMI login check over TLS. This service does not
/// subscribe to call events, execute PBX actions, or run automatically in the background.
/// </summary>
public sealed class IssabelAmiConnectionService(IOptions<IssabelIntegrationOptions> options)
{
    public async Task<IssabelAmiConnectionResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
            return new(false, "اتصال زنده Issabel غیرفعال است.");

        if (string.IsNullOrWhiteSpace(settings.Host) ||
            settings.Port is < 1 or > 65535 ||
            string.IsNullOrWhiteSpace(settings.Username) ||
            string.IsNullOrWhiteSpace(settings.Secret) ||
            settings.Username.Contains('\r') || settings.Username.Contains('\n') ||
            settings.Secret.Contains('\r') || settings.Secret.Contains('\n') ||
            !settings.RequireTls)
            return new(false, "تنظیمات اتصال Issabel ناقص یا ناامن است.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(settings.ConnectTimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(settings.Host, settings.Port, linked.Token);

            await using var network = client.GetStream();
            using var tls = new SslStream(network, leaveInnerStreamOpen: false);
            await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = settings.Host }, linked.Token);

            using var reader = new StreamReader(tls, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            await using var writer = new StreamWriter(tls, new UTF8Encoding(false), leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\r\n"
            };

            var banner = await reader.ReadLineAsync(linked.Token);
            if (banner is null || !banner.StartsWith("Asterisk Call Manager/", StringComparison.Ordinal))
                return new(false, "پاسخ دریافتی از سرویس AMI معتبر نیست.");

            var actionId = Guid.NewGuid().ToString("N");
            await writer.WriteLineAsync("Action: Login");
            await writer.WriteLineAsync($"ActionID: {actionId}");
            await writer.WriteLineAsync($"Username: {settings.Username}");
            await writer.WriteLineAsync($"Secret: {settings.Secret}");
            await writer.WriteLineAsync("Events: off");
            await writer.WriteLineAsync();

            var response = await ReadResponseBlockAsync(reader, linked.Token);
            if (!response.Any(x => x.Equals("Response: Success", StringComparison.OrdinalIgnoreCase)))
                return new(false, "ورود به AMI تأیید نشد؛ دسترسی کاربر یا تنظیمات Issabel را بررسی کنید.");

            // Close the AMI session cleanly; no event subscription or PBX command is issued.
            await writer.WriteLineAsync("Action: Logoff");
            await writer.WriteLineAsync($"ActionID: {Guid.NewGuid():N}");
            await writer.WriteLineAsync();

            return new(true, "ارتباط TLS و ورود محدود به AMI با موفقیت تأیید شد.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, "مهلت برقراری ارتباط با Issabel به پایان رسید.");
        }
        catch (AuthenticationException)
        {
            return new(false, "اعتبارسنجی TLS ناموفق بود؛ گواهی و نام میزبان Issabel را بررسی کنید.");
        }
        catch (SocketException)
        {
            return new(false, "ارتباط شبکه با میزبان و پورت تنظیم‌شده Issabel برقرار نشد.");
        }
        catch (IOException)
        {
            return new(false, "ارتباط امن با Issabel قطع شد یا پاسخ معتبر دریافت نشد.");
        }
    }

    private static async Task<List<string>> ReadResponseBlockAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        var lines = new List<string>();
        var totalCharacters = 0;
        for (var i = 0; i < 32; i++)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
                break;
            if (line.Length > 2048)
                throw new IOException("AMI response line exceeded the safety limit.");
            totalCharacters += line.Length;
            if (totalCharacters > 16 * 1024)
                throw new IOException("AMI response exceeded the safety limit.");
            if (line.Length == 0)
                break;
            lines.Add(line);
        }
        return lines;
    }
}
