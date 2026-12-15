using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record TadbirFinanceOverview(
    string DatabaseName, long FiscalPeriods, long Accounts, long DetailAccounts, long CostCenters,
    long Projects, long Transactions, long JournalLines, long Currencies,
    DateTime? FirstTransactionDate, DateTime? LastTransactionDate);

public sealed record TadbirConnectorStatus(
    bool Configured, bool IsEnabled, bool? LastTestSucceeded, DateTime? LastTestedAtUtc,
    string? Host, int? Port, string? LastTestSummary);

public sealed class TadbirFinanceReadService(
    PortalDbContext db, ICompanyScope companyScope, CompanyIntegrationSecretProtector secrets)
{
    private static readonly string[] ReadTables =
    [
        "dbo.__FiscalPeriod__", "dbo.__Account__", "dbo.__DetailAcc__", "dbo.__CostCenter__",
        "dbo.__Project__", "dbo.__Transaction__", "dbo.__Article__", "dbo.__Currency__"
    ];

    public async Task<TadbirConnectorStatus> GetStatusAsync(CancellationToken ct = default)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return new(false, false, null, null, null, null, "شرکت فعالی انتخاب نشده است.");
        var row = await db.CompanyIntegrationConnections.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Kind == CompanyIntegrationKind.SqlServerReadOnly)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Select(x => new { x.IsEnabled, x.LastTestSucceeded, x.LastTestedAtUtc, x.Host, x.Port, x.LastTestSummary })
            .FirstOrDefaultAsync(ct);
        return row is null
            ? new(false, false, null, null, null, null, "اتصال SQL تدبیر هنوز در مرکز یکپارچه‌سازی تعریف نشده است.")
            : new(true, row.IsEnabled, row.LastTestSucceeded, row.LastTestedAtUtc, row.Host, row.Port, row.LastTestSummary);
    }

    private async Task<SqlConnection> OpenReadOnlyConnectionAsync(CancellationToken ct)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            throw new InvalidOperationException("شرکت فعالی انتخاب نشده است.");
        var settings = await db.CompanyIntegrationConnections.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Kind == CompanyIntegrationKind.SqlServerReadOnly)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Select(x => new { x.Host, x.Port, x.UseTls, x.AuthMode, x.ProtectedSecret, x.IsEnabled, x.LastTestSucceeded })
            .FirstOrDefaultAsync(ct);
        if (settings is null || !settings.IsEnabled || settings.LastTestSucceeded != true || !settings.UseTls)
            throw new InvalidOperationException("اتصال زنده تدبیر غیرفعال است یا آزمون فقط‌خواندنی آن موفق نشده است.");

        var builder = new SqlConnectionStringBuilder
        {
            DataSource = $"{settings.Host.Trim()},{settings.Port}",
            InitialCatalog = "ASABACOLL",
            ApplicationName = "SabaWorkPortal Tadbir ReadOnly",
            ConnectTimeout = 5,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            Encrypt = true,
            TrustServerCertificate = false,
            Pooling = true
        };
        if (settings.AuthMode == CompanyIntegrationAuthMode.UserCredentials)
            builder.IntegratedSecurity = true;
        else if (settings.AuthMode == CompanyIntegrationAuthMode.Basic)
        {
            var secret = secrets.TryUnprotect(settings.ProtectedSecret);
            var separator = secret?.IndexOf(':') ?? -1;
            if (separator <= 0 || separator == secret!.Length - 1)
                throw new InvalidOperationException("اعتبارنامه SQL Login در دسترس نیست؛ اتصال متوقف شد.");
            builder.UserID = secret[..separator];
            builder.Password = secret[(separator + 1)..];
        }
        else throw new InvalidOperationException("روش احراز هویت اتصال SQL تدبیر معتبر نیست.");

        var connection = new SqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync(ct);
            await VerifyReadOnlyPermissionsAsync(connection, ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task VerifyReadOnlyPermissionsAsync(SqlConnection connection, CancellationToken ct)
    {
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
        foreach (var table in ReadTables)
            checks.AddRange(new[] { $"HAS_PERMS_BY_NAME('{table}','OBJECT','INSERT')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','UPDATE')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','DELETE')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','ALTER')", $"HAS_PERMS_BY_NAME('{table}','OBJECT','CONTROL')" });
        var writeCheckCount = checks.Count;
        foreach (var table in ReadTables) checks.Add($"HAS_PERMS_BY_NAME('{table}','OBJECT','SELECT')");
        await using var command = new SqlCommand("SELECT DB_NAME(), " + string.Join(", ", checks), connection) { CommandTimeout = 10 };
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct) || !string.Equals(reader.GetValue(0)?.ToString(), "ASABACOLL", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("اتصال به پایگاه اطلاعاتی مالی ASABACOLL تأیید نشد.");
        for (var index = 1; index <= writeCheckCount; index++)
            if (reader.IsDBNull(index) || Convert.ToInt32(reader.GetValue(index)) != 0)
                throw new InvalidOperationException("مجوز مدیریتی/نوشتن شناسایی شد؛ اتصال زنده برای امنیت متوقف شد.");
        for (var index = writeCheckCount + 1; index < reader.FieldCount; index++)
            if (reader.IsDBNull(index) || Convert.ToInt32(reader.GetValue(index)) != 1)
                throw new InvalidOperationException("مجوز خواندن جداول موردنیاز مالی کامل نیست.");
    }

    public async Task<TadbirFinanceOverview> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenReadOnlyConnectionAsync(cancellationToken);
        const string sql = """
            SELECT
                (SELECT COUNT_BIG(*) FROM dbo.__FiscalPeriod__),
                (SELECT COUNT_BIG(*) FROM dbo.__Account__),
                (SELECT COUNT_BIG(*) FROM dbo.__DetailAcc__),
                (SELECT COUNT_BIG(*) FROM dbo.__CostCenter__),
                (SELECT COUNT_BIG(*) FROM dbo.__Project__),
                (SELECT COUNT_BIG(*) FROM dbo.__Transaction__),
                (SELECT COUNT_BIG(*) FROM dbo.__Article__),
                (SELECT COUNT_BIG(*) FROM dbo.__Currency__),
                (SELECT MIN(TDate) FROM dbo.__Transaction__ WHERE Committed=1 AND Balanced=1),
                (SELECT MAX(TDate) FROM dbo.__Transaction__ WHERE Committed=1 AND Balanced=1);
            """;
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 20 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("گزارش ساختار مالی تدبیر دریافت نشد.");
        return new TadbirFinanceOverview(
            "ASABACOLL", reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2),
            reader.GetInt64(3), reader.GetInt64(4), reader.GetInt64(5), reader.GetInt64(6),
            reader.GetInt64(7), reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            reader.IsDBNull(9) ? null : reader.GetDateTime(9));
    }
}