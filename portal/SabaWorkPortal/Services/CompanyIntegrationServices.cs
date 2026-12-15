using System.DirectoryServices.Protocols;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record IntegrationTestResult(bool Succeeded, string Summary);

public sealed class CompanyIntegrationSecretProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector _protector =
        provider.CreateProtector("SabaWorkPortal.CompanyIntegration.Secret.v1");

    public string Protect(string secret) => _protector.Protect(secret);

    public string? TryUnprotect(string? protectedSecret)
    {
        if (string.IsNullOrWhiteSpace(protectedSecret))
            return null;

        try
        {
            return _protector.Unprotect(protectedSecret);
        }
        catch
        {
            return null;
        }
    }
}

public sealed class CompanyIntegrationConnectionTester
{
    public Task<IntegrationTestResult> TestAsync(
        CompanyIntegrationConnection connection,
        string? secret,
        CancellationToken cancellationToken)
    {
        return connection.Kind switch
        {
            CompanyIntegrationKind.ActiveDirectory => TestDirectoryAsync(connection, cancellationToken),
            CompanyIntegrationKind.RestApi or CompanyIntegrationKind.SoapApi =>
                TestWebServiceAsync(connection, secret, cancellationToken),
            CompanyIntegrationKind.SqlServerReadOnly => TestSqlServerAsync(connection, secret, cancellationToken),
            _ => Task.FromResult(new IntegrationTestResult(false, "نوع اتصال پشتیبانی نمی‌شود."))
        };
    }


    private static async Task<IntegrationTestResult> TestSqlServerAsync(CompanyIntegrationConnection connection, string? secret, CancellationToken cancellationToken)
    {
        try
        {
            await using var sql = await SqlServerReadOnlyPolicy.OpenValidatedAsync(connection, secret, cancellationToken);
            return new IntegrationTestResult(true, $"اتصال امن برقرار شد؛ پایگاه داده «{connection.DatabaseName}» فقط با مجوزهای خواندن تأیید شد.");
        }
        catch (Exception ex)
        {
            return new IntegrationTestResult(false, "اتصال SQL فقط‌خواندنی تأیید نشد: " + ex.GetBaseException().Message);
        }
    }

    private static async Task<IntegrationTestResult> TestDirectoryAsync(
        CompanyIntegrationConnection connection,
        CancellationToken cancellationToken)
    {
        if (!connection.UseTls || connection.Port is not (389 or 636))
            return new IntegrationTestResult(false, "AD requires protected LDAP on 389 or LDAPS on 636.");
        try
        {
            if (connection.Port == 636)
            {
                using var tcp = new TcpClient();
                await tcp.ConnectAsync(connection.Host.Trim(), connection.Port, cancellationToken);
                using var tls = new SslStream(tcp.GetStream(), leaveInnerStreamOpen: false);
                await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = connection.Host.Trim() }, cancellationToken);
                return new IntegrationTestResult(true, "LDAPS TLS handshake and certificate validation succeeded.");
            }

            var identifier = new LdapDirectoryIdentifier(connection.Host.Trim(), 389, fullyQualifiedDnsHostName: false, connectionless: false);
            using var ldap = new LdapConnection(identifier)
            {
                AuthType = AuthType.Negotiate,
                Credential = CredentialCache.DefaultNetworkCredentials,
                Timeout = TimeSpan.FromSeconds(8)
            };
            ldap.SessionOptions.ProtocolVersion = 3;
            ldap.SessionOptions.Signing = true;
            ldap.SessionOptions.Sealing = true;
            ldap.Bind();
            var request = new SearchRequest(string.Empty, "(objectClass=*)", SearchScope.Base, "defaultNamingContext", "dnsHostName");
            var response = (SearchResponse)ldap.SendRequest(request);
            if (response.Entries.Count != 1)
                return new IntegrationTestResult(false, "Secure SASL bind succeeded but RootDSE verification returned no entry.");
            return new IntegrationTestResult(true, "Secure SASL Negotiate bind with signing and sealing succeeded on LDAP/389.");
        }
        catch (Exception ex)
        {
            return new IntegrationTestResult(false, "Secure Active Directory bind failed: " + ex.GetBaseException().Message);
        }
    }

    private static async Task<IntegrationTestResult> TestWebServiceAsync(
        CompanyIntegrationConnection connection,
        string? secret,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(connection.EndpointUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(uri.UserInfo))
            return new IntegrationTestResult(false,
                "نشانی وب‌سرویس باید HTTPS معتبر باشد و نباید نام کاربری یا رمز در URL قرار گیرد.");

        if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return new IntegrationTestResult(false, "اتصال به Loopback مجاز نیست.");

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
            if (addresses.Length == 0 || addresses.Any(ip =>
                    IPAddress.IsLoopback(ip)
                    || ip.IsIPv6LinkLocal
                    || ip.IsIPv6Multicast
                    || ip.Equals(IPAddress.Any)
                    || ip.Equals(IPAddress.IPv6Any)
                    || ip.Equals(IPAddress.Broadcast)
                    || (ip.AddressFamily == AddressFamily.InterNetwork && ip.GetAddressBytes()[0] >= 224 && ip.GetAddressBytes()[0] <= 239)
                    || ip.ToString().StartsWith("169.254.", StringComparison.Ordinal)))
                return new IntegrationTestResult(false,
                    "نشانی سرویس به Loopback یا محدوده لینک‌محلی resolve می‌شود و برای جلوگیری از SSRF مسدود شد.");
        }
        catch (Exception ex)
        {
            return new IntegrationTestResult(false, "نام میزبان سرویس resolve نشد: " + ex.GetBaseException().Message);
        }

        try
        {
            using var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseDefaultCredentials = false,
                UseProxy = false
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };

            if (connection.AuthMode == CompanyIntegrationAuthMode.Bearer)
            {
                if (string.IsNullOrWhiteSpace(secret))
                    return new IntegrationTestResult(false, "توکن Bearer تنظیم نشده است.");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
            }
            else if (connection.AuthMode == CompanyIntegrationAuthMode.Basic)
            {
                var separator = secret?.IndexOf(':') ?? -1;
                if (separator <= 0)
                    return new IntegrationTestResult(false, "برای Basic، مقدار محرمانه باید به شکل username:password باشد.");
                var raw = Encoding.UTF8.GetBytes(secret!);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(raw));
            }

            using var request = new HttpRequestMessage(HttpMethod.Head, uri);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if ((int)response.StatusCode is >= 200 and < 300)
                return new IntegrationTestResult(true, $"وب‌سرویس پاسخ معتبر HTTP {(int)response.StatusCode} برگرداند.");

            if (response.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented)
                return new IntegrationTestResult(true,
                    $"میزبان پاسخ HTTP {(int)response.StatusCode} داد؛ ارتباط برقرار است اما HEAD پشتیبانی نمی‌شود. برای آزمون کامل، مسیر سلامت اختصاصی معرفی شود.");

            return new IntegrationTestResult(false,
                $"وب‌سرویس پاسخ HTTP {(int)response.StatusCode} برگرداند. احراز هویت یا مسیر سرویس را بررسی کنید.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new IntegrationTestResult(false, "مهلت آزمون وب‌سرویس به پایان رسید.");
        }
        catch (Exception ex)
        {
            return new IntegrationTestResult(false, "آزمون وب‌سرویس ناموفق بود: " + ex.GetBaseException().Message);
        }
    }
}
