using Microsoft.Data.SqlClient;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class SqlServerReadOnlyPolicy
{
    public static async Task<SqlConnection> OpenValidatedAsync(CompanyIntegrationConnection settings, string? password, CancellationToken cancellationToken)
    {
        if (settings.Kind != CompanyIntegrationKind.SqlServerReadOnly) throw new InvalidOperationException("این اتصال از نوع SQL Server فقط‌خواندنی نیست.");
        if (!settings.UseTls) throw new InvalidOperationException("اتصال SQL بدون TLS مجاز نیست.");
        var windowsIntegrated = settings.AuthMode == CompanyIntegrationAuthMode.WindowsIntegrated;
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.DatabaseName)
            || (!windowsIntegrated && (string.IsNullOrWhiteSpace(settings.SqlUsername) || string.IsNullOrEmpty(password))))
            throw new InvalidOperationException("میزبان و پایگاه داده الزامی است؛ برای SQL Login نام کاربری و رمز نیز لازم است.");
        if (settings.Port is < 1 or > 65535) throw new InvalidOperationException("درگاه SQL معتبر نیست.");

        var builder = new SqlConnectionStringBuilder
        {
            DataSource = $"{settings.Host.Trim()},{settings.Port}", InitialCatalog = settings.DatabaseName.Trim(),
            Encrypt = true, TrustServerCertificate = false,
            ConnectTimeout = 5, ApplicationIntent = ApplicationIntent.ReadOnly,
            ApplicationName = "SabaWorkPortal External Finance ReadOnly", PersistSecurityInfo = false, Pooling = true, MaxPoolSize = 5,
            IntegratedSecurity = windowsIntegrated
        };
        if (!windowsIntegrated) { builder.UserID = settings.SqlUsername!.Trim(); builder.Password = password!; }
        var connection = new SqlConnection(builder.ConnectionString);
        try { await connection.OpenAsync(cancellationToken); await ValidatePermissionsAsync(connection, settings.ReadProfile, cancellationToken); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    public static string[] RequiredObjects(CompanyIntegrationReadProfile profile) => profile switch
    {
        CompanyIntegrationReadProfile.TadbirFinanceV1 => ["dbo.__FiscalPeriod__", "dbo.__Transaction__", "dbo.__Article__", "dbo.__Account__"],
        CompanyIntegrationReadProfile.StandardErpViewsV1 => ["dbo.vPortalFiscalPeriods", "dbo.vPortalJournalSummary", "dbo.vPortalLatestJournals", "dbo.vPortalTrialBalance"],
        _ => throw new InvalidOperationException("پروفایل انتخاب‌شده برای SQL Server پشتیبانی نمی‌شود.")
    };

    private static async Task ValidatePermissionsAsync(SqlConnection connection, CompanyIntegrationReadProfile profile, CancellationToken ct)
    {
        var objects = RequiredObjects(profile);
        var sql = new System.Text.StringBuilder("""
            SELECT
              COALESCE(IS_SRVROLEMEMBER('sysadmin'),0), COALESCE(IS_SRVROLEMEMBER('securityadmin'),0),
              COALESCE(IS_SRVROLEMEMBER('serveradmin'),0), COALESCE(IS_SRVROLEMEMBER('dbcreator'),0),
              COALESCE(IS_SRVROLEMEMBER('setupadmin'),0), COALESCE(IS_SRVROLEMEMBER('processadmin'),0),
              COALESCE(IS_SRVROLEMEMBER('diskadmin'),0), COALESCE(IS_SRVROLEMEMBER('bulkadmin'),0),
              COALESCE(IS_MEMBER('db_owner'),0), COALESCE(IS_MEMBER('db_datawriter'),0),
              COALESCE(IS_MEMBER('db_ddladmin'),0), COALESCE(IS_MEMBER('db_securityadmin'),0),
              COALESCE(IS_MEMBER('db_datareader'),0), COALESCE(IS_MEMBER('db_backupoperator'),0),
              COALESCE(IS_MEMBER('db_accessadmin'),0),
              COALESCE(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CONTROL'),0),
              COALESCE(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY SCHEMA'),0),
              COALESCE(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE'),0),
              COALESCE(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE VIEW'),0),
              COALESCE(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE PROCEDURE'),0),
              COALESCE(HAS_PERMS_BY_NAME('dbo','SCHEMA','ALTER'),0),
              COALESCE(HAS_PERMS_BY_NAME('dbo','SCHEMA','CONTROL'),0)
            """);
        foreach (var name in objects)
        {
            var safe = name.Replace("'", "''", StringComparison.Ordinal);
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','SELECT'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','INSERT'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','UPDATE'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','DELETE'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','ALTER'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','CONTROL'),0)");
            sql.Append(", COALESCE(HAS_PERMS_BY_NAME(N'").Append(safe).Append("','OBJECT','TAKE OWNERSHIP'),0)");
        }
        sql.Append(';');
        await using var command = new SqlCommand(sql.ToString(), connection) { CommandTimeout = 8 };
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) throw new InvalidOperationException("اعتبارسنجی سطح دسترسی SQL نتیجه‌ای برنگرداند.");
        for (var i = 0; i < 22; i++)
            if (Convert.ToInt32(reader.GetValue(i)) != 0)
                throw new InvalidOperationException("حساب SQL دارای نقش مدیریتی یا مجوز نوشتن گسترده است؛ حساب باید فقط‌خواندنی و بدون نقش‌های مدیریتی باشد.");
        var index = 22;
        foreach (var name in objects)
        {
            var select = Convert.ToInt32(reader.GetValue(index++));
            var insert = Convert.ToInt32(reader.GetValue(index++));
            var update = Convert.ToInt32(reader.GetValue(index++));
            var delete = Convert.ToInt32(reader.GetValue(index++));
            var alter = Convert.ToInt32(reader.GetValue(index++));
            var control = Convert.ToInt32(reader.GetValue(index++));
            var takeOwnership = Convert.ToInt32(reader.GetValue(index++));
            if (select != 1 || insert != 0 || update != 0 || delete != 0 || alter != 0 || control != 0 || takeOwnership != 0)
                throw new InvalidOperationException($"مجوزهای شیء {name} باید فقط SELECT باشند؛ دسترسی نوشتن یا نبود مجوز خواندن پذیرفته نیست.");
        }
    }
}