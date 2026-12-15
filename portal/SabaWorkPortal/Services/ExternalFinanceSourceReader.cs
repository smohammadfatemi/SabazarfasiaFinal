using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ExternalFinancePeriodSummary(int Id, int Number, string Name, DateTime? StartDate, DateTime? EndDate,
    long DocumentCount, long PostedDocumentCount, long UnpostedDocumentCount, long LineCount, decimal DebitTotal, decimal CreditTotal);
public sealed record ExternalFinanceJournalSummary(int Id, int Number, DateTime? Date, int FiscalPeriodId, bool IsCommitted, bool IsBalanced,
    string? Description, long LineCount, decimal DebitTotal, decimal CreditTotal);
public sealed record ExternalFinanceReadResult(string SourceName, string DatabaseName, string Profile, DateTime ReadAtUtc,
    int RowCount, string Sha256, IReadOnlyList<ExternalFinancePeriodSummary> Periods, IReadOnlyList<ExternalFinanceJournalSummary> LatestJournals);

public sealed class ExternalFinanceSourceReader(CompanyIntegrationSecretProtector secrets)
{
    public async Task<ExternalFinanceReadResult> ReadAsync(CompanyIntegrationConnection settings, CancellationToken ct = default)
    {
        if (!settings.IsEnabled) throw new InvalidOperationException("اتصال منبع مالی غیرفعال است.");
        var password = secrets.TryUnprotect(settings.ProtectedSecret);
        await using var connection = await SqlServerReadOnlyPolicy.OpenValidatedAsync(settings, password, ct);
        return settings.ReadProfile switch
        {
            CompanyIntegrationReadProfile.TadbirFinanceV1 => await ReadTadbirAsync(settings, connection, ct),
            CompanyIntegrationReadProfile.StandardErpViewsV1 => await ReadStandardViewsAsync(settings, connection, ct),
            _ => throw new InvalidOperationException("پروفایل خواندن SQL معتبر نیست.")
        };
    }

    private static async Task<ExternalFinanceReadResult> ReadTadbirAsync(CompanyIntegrationConnection settings, SqlConnection connection, CancellationToken ct)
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
        return CreateResult(settings, periods, journals);
    }

    private static async Task<ExternalFinanceReadResult> ReadStandardViewsAsync(CompanyIntegrationConnection settings, SqlConnection connection, CancellationToken ct)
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
        return CreateResult(settings, periods, journals);
    }

    private static ExternalFinanceReadResult CreateResult(CompanyIntegrationConnection settings,
        IReadOnlyList<ExternalFinancePeriodSummary> periods, IReadOnlyList<ExternalFinanceJournalSummary> journals)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new { periods, journals });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
        var rowCount = periods.Sum(x => checked((int)Math.Min(int.MaxValue, x.DocumentCount + x.LineCount)));
        return new(settings.Name, settings.DatabaseName ?? "", settings.ReadProfile.ToString(), DateTime.UtcNow, rowCount, hash, periods, journals);
    }
}