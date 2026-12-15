using System.Data;
using System.Net;
using System.Net.Sockets;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ExternalFinancePeriodSummary(int Id, int Number, string Name, DateTime? StartDate, DateTime? EndDate,
    long DocumentCount, long PostedDocumentCount, long UnpostedDocumentCount, long LineCount, decimal DebitTotal, decimal CreditTotal);
public sealed record ExternalFinanceJournalSummary(int Id, int Number, DateTime? Date, int FiscalPeriodId, bool IsCommitted, bool IsBalanced,
    string? Description, long LineCount, decimal DebitTotal, decimal CreditTotal);
public sealed record ExternalFinanceAccountBalance(string AccountCode, string? AccountName, int AccountLevel, int Category,
    string? ParentCode, long LineCount, decimal DebitTotal, decimal CreditTotal);
public sealed record ExternalFinanceReadResult(string SourceName, string DatabaseName, string Profile, DateTime ReadAtUtc,
    int RowCount, string Sha256, IReadOnlyList<ExternalFinancePeriodSummary> Periods,
    IReadOnlyList<ExternalFinanceJournalSummary> LatestJournals,
    IReadOnlyList<ExternalFinanceAccountBalance> TrialBalance, int? TrialBalanceFiscalPeriodId);

public sealed class ExternalFinanceSourceReader(CompanyIntegrationSecretProtector secrets)
{
    public Task<ExternalFinanceReadResult> ReadAsync(CompanyIntegrationConnection settings, CancellationToken ct = default)
        => ReadAsync(settings, null, ct);

    public async Task<ExternalFinanceReadResult> ReadAsync(CompanyIntegrationConnection settings, int? fiscalPeriodId, CancellationToken ct = default)
    {
        if (!settings.IsEnabled) throw new InvalidOperationException("اتصال منبع مالی غیرفعال است.");
        var password = secrets.TryUnprotect(settings.ProtectedSecret);
        if (settings.Kind == CompanyIntegrationKind.RestApi)
            return await ReadRestJsonAsync(settings, password, fiscalPeriodId, ct);
        await using var connection = await SqlServerReadOnlyPolicy.OpenValidatedAsync(settings, password, ct);
        return settings.ReadProfile switch
        {
            CompanyIntegrationReadProfile.TadbirFinanceV1 => await ReadTadbirAsync(settings, connection, fiscalPeriodId, ct),
            CompanyIntegrationReadProfile.StandardErpViewsV1 => await ReadStandardViewsAsync(settings, connection, fiscalPeriodId, ct),
            _ => throw new InvalidOperationException("پروفایل خواندن SQL معتبر نیست.")
        };
    }

    private static async Task<ExternalFinanceReadResult> ReadTadbirAsync(CompanyIntegrationConnection settings, SqlConnection connection, int? fiscalPeriodId, CancellationToken ct)
    {
        const string periodSql = """
            SELECT fp.Id,fp.FPNo,fp.Name,fp.StartDate,fp.EndDate,
                (SELECT COUNT_BIG(*) FROM dbo.__Transaction__ t WHERE t.FPId=fp.Id),
                (SELECT COUNT_BIG(*) FROM dbo.__Transaction__ t WHERE t.FPId=fp.Id AND t.Committed=1 AND t.Balanced=1),
                (SELECT COUNT_BIG(*) FROM dbo.__Transaction__ t WHERE t.FPId=fp.Id AND (ISNULL(t.Committed,0)<>1 OR ISNULL(t.Balanced,0)<>1)),
                (SELECT COUNT_BIG(*) FROM dbo.__Article__ a WHERE a.FPId=fp.Id),
                COALESCE((SELECT SUM(CONVERT(decimal(38,4),ISNULL(a.Debit,0))) FROM dbo.__Article__ a JOIN dbo.__Transaction__ t ON t.Id=a.TransId AND t.FPId=a.FPId WHERE t.FPId=fp.Id AND t.Committed=1 AND t.Balanced=1),0),
                COALESCE((SELECT SUM(CONVERT(decimal(38,4),ISNULL(a.Credit,0))) FROM dbo.__Article__ a JOIN dbo.__Transaction__ t ON t.Id=a.TransId AND t.FPId=a.FPId WHERE t.FPId=fp.Id AND t.Committed=1 AND t.Balanced=1),0)
            FROM dbo.__FiscalPeriod__ fp WHERE fp.Id>0 ORDER BY fp.FPNo;
            """;
        var periods = new List<ExternalFinancePeriodSummary>();
        await using (var cmd = new SqlCommand(periodSql, connection) { CommandTimeout = 20 })
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                periods.Add(new(r.GetInt16(0), r.GetInt16(1), r.IsDBNull(2) ? "" : r.GetString(2).Trim(),
                    r.IsDBNull(3) ? null : r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetDateTime(4),
                    r.GetInt64(5), r.GetInt64(6), r.GetInt64(7), r.GetInt64(8), r.GetDecimal(9), r.GetDecimal(10)));

        const string journalSql = """
            SELECT TOP (25) t.Id,t.SanadNo,t.TDate,t.FPId,
                CAST(CASE WHEN t.Committed=1 THEN 1 ELSE 0 END AS bit),
                CAST(CASE WHEN t.Balanced=1 THEN 1 ELSE 0 END AS bit),t.TDesc,COUNT_BIG(a.Id),
                COALESCE(SUM(CONVERT(decimal(38,4),ISNULL(a.Debit,0))),0),
                COALESCE(SUM(CONVERT(decimal(38,4),ISNULL(a.Credit,0))),0)
            FROM dbo.__Transaction__ t LEFT JOIN dbo.__Article__ a ON a.TransId=t.Id AND a.FPId=t.FPId
            WHERE t.FPId>0
            GROUP BY t.Id,t.SanadNo,t.TDate,t.FPId,t.Committed,t.Balanced,t.TDesc
            ORDER BY t.TDate DESC,t.SanadNo DESC;
            """;
        var journals = new List<ExternalFinanceJournalSummary>();
        await using (var cmd = new SqlCommand(journalSql, connection) { CommandTimeout = 20 })
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                journals.Add(new(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetDateTime(2), r.GetInt16(3),
                    r.GetBoolean(4), r.GetBoolean(5), r.IsDBNull(6) ? null : r.GetString(6).Trim(),
                    r.GetInt64(7), r.GetDecimal(8), r.GetDecimal(9)));
        if (fiscalPeriodId.HasValue && !periods.Any(x => x.Id == fiscalPeriodId.Value))
            throw new InvalidOperationException("دوره مالی انتخاب‌شده در منبع تدبیر وجود ندارد.");
        var trialBalance = fiscalPeriodId.HasValue
            ? await ReadTadbirTrialBalanceAsync(connection, fiscalPeriodId.Value, ct)
            : Array.Empty<ExternalFinanceAccountBalance>();
        return CreateResult(settings, periods, journals, trialBalance: trialBalance,
            trialBalanceFiscalPeriodId: fiscalPeriodId);
    }

    private static async Task<IReadOnlyList<ExternalFinanceAccountBalance>> ReadTadbirTrialBalanceAsync(
        SqlConnection connection, int fiscalPeriodId, CancellationToken ct)
    {
        const string sql = """
            SELECT a.AccountId, ac.Name, ac.AccLevel, ac.Category, ac.ParentId, COUNT_BIG(a.Id),
                COALESCE(SUM(CONVERT(decimal(38,4),ISNULL(a.Debit,0))),0),
                COALESCE(SUM(CONVERT(decimal(38,4),ISNULL(a.Credit,0))),0)
            FROM dbo.__Article__ a
            JOIN dbo.__Transaction__ t ON t.Id=a.TransId AND t.FPId=a.FPId
            LEFT JOIN dbo.__Account__ ac ON ac.FullId=a.AccountId AND ac.FPId=a.FPId
            WHERE a.FPId=@FiscalPeriodId AND t.Committed=1 AND t.Balanced=1
            GROUP BY a.AccountId,ac.Name,ac.AccLevel,ac.Category,ac.ParentId
            ORDER BY a.AccountId;
            """;
        var rows = new List<ExternalFinanceAccountBalance>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 45 };
        command.Parameters.Add("@FiscalPeriodId", SqlDbType.SmallInt).Value = checked((short)fiscalPeriodId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            rows.Add(new ExternalFinanceAccountBalance(
                reader.GetString(0).Trim(), reader.IsDBNull(1) ? null : reader.GetString(1).Trim(),
                reader.IsDBNull(2) ? 0 : reader.GetInt16(2), reader.IsDBNull(3) ? 0 : reader.GetInt16(3),
                reader.IsDBNull(4) ? null : reader.GetString(4).Trim(), reader.GetInt64(5),
                reader.GetDecimal(6), reader.GetDecimal(7)));
        return rows;
    }

    private static async Task<ExternalFinanceReadResult> ReadStandardViewsAsync(CompanyIntegrationConnection settings, SqlConnection connection, int? fiscalPeriodId, CancellationToken ct)
    {
        const string sql = """
            SELECT p.Id,p.Code,p.Name,p.StartDate,p.EndDate,s.DocumentCount,s.PostedDocumentCount,s.UnpostedDocumentCount,
                   s.LineCount,s.DebitTotal,s.CreditTotal
            FROM dbo.vPortalFiscalPeriods p LEFT JOIN dbo.vPortalJournalSummary s ON s.FiscalPeriodId=p.Id ORDER BY p.StartDate;
            """;
        var periods = new List<ExternalFinancePeriodSummary>();
        await using (var cmd = new SqlCommand(sql, connection) { CommandTimeout = 20 })
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                periods.Add(new(Convert.ToInt32(r.GetValue(0)), Convert.ToInt32(r.GetValue(1)), r.IsDBNull(2) ? "" : r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetDateTime(4),
                    Convert.ToInt64(r.GetValue(5)), Convert.ToInt64(r.GetValue(6)), Convert.ToInt64(r.GetValue(7)),
                    Convert.ToInt64(r.GetValue(8)), Convert.ToDecimal(r.GetValue(9)), Convert.ToDecimal(r.GetValue(10))));
        const string latestSql = """
            SELECT TOP (25) Id,Number,Date,FiscalPeriodId,IsCommitted,IsBalanced,Description,LineCount,DebitTotal,CreditTotal
            FROM dbo.vPortalLatestJournals ORDER BY Date DESC,Number DESC;
            """;
        var journals = new List<ExternalFinanceJournalSummary>();
        await using (var cmd = new SqlCommand(latestSql, connection) { CommandTimeout = 20 })
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                journals.Add(new(Convert.ToInt32(r.GetValue(0)), Convert.ToInt32(r.GetValue(1)), r.IsDBNull(2) ? null : r.GetDateTime(2),
                    Convert.ToInt32(r.GetValue(3)), r.GetBoolean(4), r.GetBoolean(5), r.IsDBNull(6) ? null : r.GetString(6),
                    Convert.ToInt64(r.GetValue(7)), Convert.ToDecimal(r.GetValue(8)), Convert.ToDecimal(r.GetValue(9))));
        if (fiscalPeriodId.HasValue && !periods.Any(x => x.Id == fiscalPeriodId.Value))
            throw new InvalidOperationException("دوره مالی انتخاب‌شده در منبع ERP وجود ندارد.");
        var trialBalance = fiscalPeriodId.HasValue
            ? await ReadStandardTrialBalanceAsync(connection, fiscalPeriodId.Value, ct)
            : Array.Empty<ExternalFinanceAccountBalance>();
        return CreateResult(settings, periods, journals, trialBalance: trialBalance,
            trialBalanceFiscalPeriodId: fiscalPeriodId);
    }

    private static async Task<IReadOnlyList<ExternalFinanceAccountBalance>> ReadStandardTrialBalanceAsync(
        SqlConnection connection, int fiscalPeriodId, CancellationToken ct)
    {
        const string sql = """
            SELECT AccountCode,AccountName,AccountLevel,Category,ParentCode,LineCount,DebitTotal,CreditTotal
            FROM dbo.vPortalTrialBalance WHERE FiscalPeriodId=@FiscalPeriodId ORDER BY AccountCode;
            """;
        var rows = new List<ExternalFinanceAccountBalance>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 45 };
        command.Parameters.Add("@FiscalPeriodId", SqlDbType.Int).Value = fiscalPeriodId;
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            rows.Add(new ExternalFinanceAccountBalance(
                reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1),
                Convert.ToInt32(reader.GetValue(2)), Convert.ToInt32(reader.GetValue(3)),
                reader.IsDBNull(4) ? null : reader.GetString(4), Convert.ToInt64(reader.GetValue(5)),
                Convert.ToDecimal(reader.GetValue(6)), Convert.ToDecimal(reader.GetValue(7))));
        return rows;
    }


    private sealed class StandardRestFinancePayload
    {
        public string? SchemaVersion { get; set; }
        public string? SourceName { get; set; }
        public string? DatabaseName { get; set; }
        public List<ExternalFinancePeriodSummary> Periods { get; set; } = [];
        public List<ExternalFinanceJournalSummary> LatestJournals { get; set; } = [];
        public List<ExternalFinanceAccountBalance> TrialBalance { get; set; } = [];
    }

    private async Task<ExternalFinanceReadResult> ReadRestJsonAsync(
        CompanyIntegrationConnection settings, string? secret, int? fiscalPeriodId, CancellationToken ct)
    {
        if (!Uri.TryCreate(settings.EndpointUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidOperationException("نشانی منبع REST باید HTTPS باشد و نباید اعتبارنامه در URL قرار گیرد.");
        if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("نشانی Loopback برای منبع REST مجاز نیست.");
        var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, ct);
        if (addresses.Length == 0 || addresses.Any(ip => IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal
            || ip.IsIPv6Multicast || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any)
            || ip.Equals(IPAddress.Broadcast) || (ip.AddressFamily == AddressFamily.InterNetwork && ip.GetAddressBytes()[0] is >= 224 and <= 239)
            || ip.ToString().StartsWith("169.254.", StringComparison.Ordinal)))
            throw new InvalidOperationException("مقصد REST به Loopback یا Link-local resolve می‌شود و برای جلوگیری از SSRF مسدود شد.");

        if (fiscalPeriodId.HasValue)
        {
            var uriBuilder = new UriBuilder(uri);
            var query = uriBuilder.Query.TrimStart('?');
            uriBuilder.Query = string.IsNullOrEmpty(query)
                ? $"fiscalPeriodId={fiscalPeriodId.Value}"
                : $"{query}&fiscalPeriodId={fiscalPeriodId.Value}";
            uri = uriBuilder.Uri;
        }

        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false, UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (settings.AuthMode == CompanyIntegrationAuthMode.Bearer)
        {
            if (string.IsNullOrWhiteSpace(secret)) throw new InvalidOperationException("توکن Bearer تنظیم نشده است.");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        }
        else if (settings.AuthMode == CompanyIntegrationAuthMode.Basic)
        {
            if (string.IsNullOrWhiteSpace(secret) || !secret.Contains(':'))
                throw new InvalidOperationException("اعتبارنامه Basic باید به شکل username:password باشد.");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(secret)));
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"منبع REST پاسخ HTTP {(int)response.StatusCode} برگرداند.");
        if (response.Content.Headers.ContentLength is > 10_485_760)
            throw new InvalidOperationException("حجم پاسخ REST از سقف ۱۰ مگابایت بیشتر است.");

        await using var input = await response.Content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            if (output.Length + read > 10_485_760)
                throw new InvalidOperationException("حجم پاسخ REST از سقف ۱۰ مگابایت بیشتر است.");
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        var raw = output.ToArray();
        var payload = JsonSerializer.Deserialize<StandardRestFinancePayload>(raw,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (payload is null || payload.SchemaVersion != "1.0")
            throw new InvalidOperationException("ساختار پاسخ REST معتبر نیست؛ schemaVersion باید 1.0 باشد.");
        if (payload.Periods.Count > 500 || payload.LatestJournals.Count > 100 || payload.TrialBalance.Count > 10000)
            throw new InvalidOperationException("تعداد ردیف‌های پاسخ REST از سقف مجاز بیشتر است.");
        if (payload.Periods.Any(x => x.Id <= 0 || x.DocumentCount < 0 || x.LineCount < 0)
            || payload.LatestJournals.Any(x => x.Id <= 0 || x.LineCount < 0)
            || payload.TrialBalance.Any(x => string.IsNullOrWhiteSpace(x.AccountCode) || x.LineCount < 0))
            throw new InvalidOperationException("پاسخ REST شامل شناسه یا شمارنده نامعتبر است.");

        var hash = Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        if (fiscalPeriodId.HasValue && payload.TrialBalance.Count == 0)
            throw new InvalidOperationException("پاسخ REST برای دوره انتخاب‌شده تراز آزمایشی برنگرداند.");
        return CreateResult(settings, payload.Periods, payload.LatestJournals, hash,
            payload.SourceName, payload.DatabaseName, payload.TrialBalance, fiscalPeriodId);
    }

    private static ExternalFinanceReadResult CreateResult(CompanyIntegrationConnection settings,
        IReadOnlyList<ExternalFinancePeriodSummary> periods, IReadOnlyList<ExternalFinanceJournalSummary> journals,
        string? sourceHash = null, string? sourceName = null, string? databaseName = null,
        IReadOnlyList<ExternalFinanceAccountBalance>? trialBalance = null, int? trialBalanceFiscalPeriodId = null)
    {
        trialBalance ??= Array.Empty<ExternalFinanceAccountBalance>();
        var json = System.Text.Json.JsonSerializer.Serialize(new { periods, journals, trialBalance, trialBalanceFiscalPeriodId });
        var hash = sourceHash ?? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
        var totalRows = periods.Sum(x => x.DocumentCount + x.LineCount) + trialBalance.Count;
        var rowCount = checked((int)Math.Min(int.MaxValue, totalRows));
        return new(sourceName ?? settings.Name, databaseName ?? settings.DatabaseName ?? "", settings.ReadProfile.ToString(),
            DateTime.UtcNow, rowCount, hash, periods, journals, trialBalance, trialBalanceFiscalPeriodId);
    }
}