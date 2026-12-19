using System.DirectoryServices.Protocols;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using Microsoft.Data.SqlClient;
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
            CompanyIntegrationKind.SqlServerReadOnly =>
                TestSqlServerReadOnlyAsync(connection, secret, cancellationToken),
            _ => Task.FromResult(new IntegrationTestResult(false, "نوع اتصال پشتیبانی نمی‌شود."))
        };
    }

    private static async Task<IntegrationTestResult> TestSqlServerReadOnlyAsync(CompanyIntegrationConnection connection, string? secret, CancellationToken cancellationToken)
    {
        if (!connection.UseTls)
            return new IntegrationTestResult(false, "اتصال SQL Server فقط با رمزنگاری TLS مجاز است.");
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = $"{connection.Host.Trim()},{connection.Port}",
            InitialCatalog = "ASABACOLL",
            ApplicationName = "SabaWorkPortal Tadbir ReadOnly",
            ConnectTimeout = 5,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            Encrypt = true,
            TrustServerCertificate = false,
            Pooling = true
        };
        if (connection.AuthMode == CompanyIntegrationAuthMode.UserCredentials)
            builder.IntegratedSecurity = true;
        else if (connection.AuthMode == CompanyIntegrationAuthMode.Basic)
        {
            var separator = secret?.IndexOf(':') ?? -1;
            if (separator <= 0 || separator == secret!.Length - 1)
                return new IntegrationTestResult(false, "SQL Login باید به‌شکل username:password وارد شود.");
            builder.UserID = secret[..separator];
            builder.Password = secret[(separator + 1)..];
        }
        else return new IntegrationTestResult(false, "روش احراز هویت SQL Server معتبر نیست.");

        try
        {
            await using var sql = new SqlConnection(builder.ConnectionString);
            await sql.OpenAsync(cancellationToken);
            var checks = new List<string>
            {
                "IS_SRVROLEMEMBER('sysadmin')", "IS_SRVROLEMEMBER('securityadmin')",
                "IS_SRVROLEMEMBER('serveradmin')", "IS_SRVROLEMEMBER('dbcreator')",
                "IS_SRVROLEMEMBER('setupadmin')", "IS_SRVROLEMEMBER('processadmin')",
                "IS_SRVROLEMEMBER('diskadmin')", "IS_SRVROLEMEMBER('bulkadmin')",
                "IS_MEMBER('db_owner')", "IS_MEMBER('db_datawriter')",
                "IS_MEMBER('db_ddladmin')", "IS_MEMBER('db_securityadmin')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CONTROL')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY SCHEMA')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY USER')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY ROLE')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','TAKE OWNERSHIP')"
            };
            var tables = new[] { "dbo.__FiscalPeriod__", "dbo.__Account__", "dbo.__DetailAcc__", "dbo.__CostCenter__", "dbo.__Project__", "dbo.__Transaction__", "dbo.__Article__", "dbo.__Currency__" };
            foreach (var table in tables)
                checks.AddRange(new[] { $"HAS_PERMS_BY_NAME('{table}','OBJECT','INSERT')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','UPDATE')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','DELETE')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','ALTER')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','CONTROL')" });
            var writeCheckCount = checks.Count;
            foreach (var table in tables) checks.Add($"HAS_PERMS_BY_NAME('{table}','OBJECT','SELECT')");
            var query = "SELECT DB_NAME(), " + string.Join(", ", checks);
            await using var command = new SqlCommand(query, sql) { CommandTimeout = 10 };
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken) || !string.Equals(reader.GetValue(0)?.ToString(), "ASABACOLL", StringComparison.OrdinalIgnoreCase))
                return new IntegrationTestResult(false, "پایگاه اطلاعاتی ASABACOLL در مقصد پیدا نشد.");
            for (var index = 1; index <= writeCheckCount; index++)
                if (reader.IsDBNull(index) || Convert.ToInt32(reader.GetValue(index)) != 0)
                    return new IntegrationTestResult(false, "حساب SQL دارای دسترسی مدیریتی یا نوشتن است؛ اتصال رد شد.");
            for (var index = writeCheckCount + 1; index < reader.FieldCount; index++)
                if (reader.IsDBNull(index) || Convert.ToInt32(reader.GetValue(index)) != 1)
                    return new IntegrationTestResult(false, "مجوز خواندن یکی از جداول موردنیاز تدبیر وجود ندارد.");
            return new IntegrationTestResult(true, "اتصال TLS به ASABACOLL موفق است؛ دسترسی فقط‌خواندنی تأیید شد.");
        }
        catch (Exception ex)
        {
            return new IntegrationTestResult(false, "آزمون اتصال SQL Server ناموفق بود: " + ex.GetBaseException().Message);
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
            || !string.IsNullOrEmpty(uri.UserInfo))
            return new IntegrationTestResult(false, "نشانی وب‌سرویس معتبر نیست.");

        // Temporary, explicitly allow-listed private bridge until the user installs a trusted HTTPS certificate.
        var temporaryTadbirHttp = uri.Scheme == Uri.UriSchemeHttp
            && uri.Host == "192.168.10.18" && uri.Port == 8085
            && uri.AbsolutePath == "/health" && string.IsNullOrEmpty(uri.Query);
        if (uri.Scheme != Uri.UriSchemeHttps && !temporaryTadbirHttp)
            return new IntegrationTestResult(false, "HTTP فقط برای وب‌سرویس موقت تدبیر در شبکه خصوصی و پورت 8085 مجاز است.");

        if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return new IntegrationTestResult(false, "اتصال به Loopback مجاز نیست.");

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
            if (temporaryTadbirHttp && (addresses.Length != 1 || !addresses[0].Equals(IPAddress.Parse("192.168.10.18"))))
                return new IntegrationTestResult(false, "مقصد HTTP موقت با IP مجاز سرور تدبیر مطابقت ندارد.");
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

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if ((int)response.StatusCode is >= 200 and < 300)
            {
                if (temporaryTadbirHttp)
                {
                    using var probe = new HttpRequestMessage(HttpMethod.Get,
                        new UriBuilder(uri.Scheme, uri.Host, uri.Port, "/api/v1/sales/customers")
                        { Query = "fiscalPeriodId=21&page=1&pageSize=1" }.Uri);
                    using var probeResponse = await client.SendAsync(probe, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    if (probeResponse.StatusCode == HttpStatusCode.Unauthorized)
                        return new IntegrationTestResult(false, "وب‌سرویس پاسخ داد اما توکن دسترسی معتبر نیست.");
                    if (!probeResponse.IsSuccessStatusCode)
                        return new IntegrationTestResult(false, $"آزمون API فروش ناموفق بود: HTTP {(int)probeResponse.StatusCode}.");
                    return new IntegrationTestResult(true, "اتصال به وب‌سرویس زنده تدبیر و آزمون API مشتریان موفق است؛ مسیر موقت فقط‌خواندنی در شبکه داخلی.");
                }
                return new IntegrationTestResult(true, $"وب‌سرویس پاسخ معتبر HTTP {(int)response.StatusCode} برگرداند.");
            }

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
