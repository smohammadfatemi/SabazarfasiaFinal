using System.Data;
using Microsoft.Data.SqlClient;

namespace SabaWorkPortal.Services;

public sealed record TadbirFinanceOverview(
    string DatabaseName,
    long FiscalPeriods,
    long Accounts,
    long DetailAccounts,
    long CostCenters,
    long Projects,
    long Transactions,
    long JournalLines,
    long Currencies,
    DateTime? FirstTransactionDate,
    DateTime? LastTransactionDate);

public sealed class TadbirFinanceReadService(IConfiguration configuration)
{
    private static readonly string[] ReadTables =
    [
        "dbo.__FiscalPeriod__",
        "dbo.__Account__",
        "dbo.__DetailAcc__",
        "dbo.__CostCenter__",
        "dbo.__Project__",
        "dbo.__Transaction__",
        "dbo.__Article__",
        "dbo.__Currency__"
    ];

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration.GetConnectionString("TadbirFinanceReadOnly"));

    private async Task<SqlConnection> OpenReadOnlyConnectionAsync(CancellationToken cancellationToken)
    {
        var configured = configuration.GetConnectionString("TadbirFinanceReadOnly");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("اتصال فقط‌خواندنی مالی تدبیر پیکربندی نشده است.");

        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "ASABACOLL",
            ApplicationName = "SabaWorkPortal Finance ReadOnly",
            ConnectTimeout = 5,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            Encrypt = true,
            TrustServerCertificate = false,
            Pooling = true
        };

        var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var permissionColumns = string.Join(",",
            new[]
            {
                "IS_SRVROLEMEMBER('sysadmin')",
                "IS_SRVROLEMEMBER('securityadmin')",
                "IS_SRVROLEMEMBER('serveradmin')",
                "IS_SRVROLEMEMBER('dbcreator')",
                "IS_SRVROLEMEMBER('setupadmin')",
                "IS_SRVROLEMEMBER('processadmin')",
                "IS_SRVROLEMEMBER('diskadmin')",
                "IS_SRVROLEMEMBER('bulkadmin')",
                "IS_MEMBER('db_owner')",
                "IS_MEMBER('db_datawriter')",
                "IS_MEMBER('db_ddladmin')",
                "IS_MEMBER('db_securityadmin')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CONTROL')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY SCHEMA')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY USER')",
                "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY ROLE')"
            }
            .Concat(ReadTables.SelectMany(table => new[]
            {
                $"HAS_PERMS_BY_NAME('{table}','OBJECT','INSERT')",
                $"HAS_PERMS_BY_NAME('{table}','OBJECT','UPDATE')",
                $"HAS_PERMS_BY_NAME('{table}','OBJECT','DELETE')"
            }))
            .Concat(ReadTables.Select(table => $"HAS_PERMS_BY_NAME('{table}','OBJECT','SELECT')")));

        var checkSql = $"""
            SELECT DB_NAME(),
                   CONVERT(nvarchar(30), DATABASEPROPERTYEX(DB_NAME(),'Updateability')),
                   {permissionColumns};
            """;

        await using var command = new SqlCommand(checkSql, connection) { CommandTimeout = 10 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)
            || !string.Equals(reader.GetString(0), "ASABACOLL", StringComparison.OrdinalIgnoreCase))
        {
            await connection.DisposeAsync();
            throw new InvalidOperationException("اتصال تدبیر به پایگاه اطلاعات مالی مورد انتظار متصل نشده است.");
        }

        // Any elevated role or write permission is a hard stop; ApplicationIntent=ReadOnly is not a security boundary.
        for (var i = 2; i < 2 + 17 + ReadTables.Length * 3; i++)
        {
            if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 0)
            {
                await connection.DisposeAsync();
                throw new InvalidOperationException("حساب اتصال تدبیر دارای دسترسی مدیریتی یا نوشتن است؛ اتصال مالی متوقف شد.");
            }
        }

        var selectStart = 2 + 17 + ReadTables.Length * 3;
        for (var i = selectStart; i < reader.FieldCount; i++)
        {
            if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 1)
            {
                await connection.DisposeAsync();
                throw new InvalidOperationException("حساب اتصال تدبیر مجوز خواندن یکی از جداول موردنیاز مالی را ندارد.");
            }
        }

        await reader.DisposeAsync();
        return connection;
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
            "ASABACOLL",
            reader.GetInt64(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            reader.GetInt64(3),
            reader.GetInt64(4),
            reader.GetInt64(5),
            reader.GetInt64(6),
            reader.GetInt64(7),
            reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            reader.IsDBNull(9) ? null : reader.GetDateTime(9));
    }
}
