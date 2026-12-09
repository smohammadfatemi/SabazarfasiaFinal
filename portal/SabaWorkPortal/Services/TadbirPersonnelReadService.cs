using Microsoft.Data.SqlClient;

namespace SabaWorkPortal.Services;

public sealed record TadbirPersonnelItem(
    int TadbirPersonId, string EmployeeNumber, string FirstName, string LastName,
    string? Department, string? PositionTitle, string? EmploymentType, bool IsActive,
    DateTime? EmploymentEffectiveDate);

public sealed record TadbirPersonnelOrder(
    int Code, DateTime? IssueDate, DateTime? EffectiveDate, string? Department,
    string? PositionTitle, string? JobTitle, string? EmploymentType);

public sealed record TadbirPersonnelLeave(
    DateTime? StartDate, DateTime? EndDate, string? Reason, double? Days,
    double? Hours, string? Description);

public sealed class TadbirPersonnelReadService(IConfiguration configuration)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration.GetConnectionString("TadbirPersonnel"));

    private async Task<SqlConnection> OpenReadOnlyConnectionAsync(CancellationToken cancellationToken)
    {
        var configured = configuration.GetConnectionString("TadbirPersonnel");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Tadbir personnel connection is not configured.");

        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "SABACOLL", Encrypt = true, TrustServerCertificate = false,
            ConnectTimeout = 5, ApplicationName = "SabaWorkPortal Personnel ReadOnly"
        };
        var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        const string check = """
            SELECT
                IS_SRVROLEMEMBER('sysadmin'), IS_SRVROLEMEMBER('securityadmin'),
                IS_SRVROLEMEMBER('serveradmin'), IS_SRVROLEMEMBER('dbcreator'),
                IS_SRVROLEMEMBER('setupadmin'), IS_SRVROLEMEMBER('processadmin'),
                IS_SRVROLEMEMBER('diskadmin'), IS_SRVROLEMEMBER('bulkadmin'),
                IS_MEMBER('db_owner'), IS_MEMBER('db_datawriter'),
                IS_MEMBER('db_ddladmin'), IS_MEMBER('db_securityadmin'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__','OBJECT','INSERT'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__','OBJECT','UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__','OBJECT','DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__','OBJECT','INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__','OBJECT','UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__','OBJECT','DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpKarkardCardex__','OBJECT','INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpKarkardCardex__','OBJECT','UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpKarkardCardex__','OBJECT','DELETE'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayOrg__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayPost__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayJob__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpType__','OBJECT','SELECT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpKarkardCardex__','OBJECT','SELECT');
            """;
        await using var command = new SqlCommand(check, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            await connection.DisposeAsync();
            throw new InvalidOperationException("Unable to validate Tadbir SQL permissions.");
        }
        for (var i = 0; i < 21; i++)
        {
            if (!reader.IsDBNull(i) && Convert.ToInt32(reader.GetValue(i)) != 0)
            {
                await connection.DisposeAsync();
                throw new InvalidOperationException("Tadbir SQL account has write or elevated permissions.");
            }
        }
        for (var i = 21; i < reader.FieldCount; i++)
        {
            if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 1)
            {
                await connection.DisposeAsync();
                throw new InvalidOperationException("Tadbir SQL account is missing an explicit read permission.");
            }
        }
        await reader.DisposeAsync();
        return connection;
    }

    public async Task<IReadOnlyList<TadbirPersonnelItem>> GetPeopleAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenReadOnlyConnectionAsync(cancellationToken);
        const string sql = """
            SELECT p.Id, CONVERT(varchar(32), p.Code), p.Name, p.Family,
                   org.Name, COALESCE(post.Name, job.Name), et.Name,
                   CAST(CASE WHEN p.LRes <> -1 THEN 1 ELSE 0 END AS bit), h.EjraDate
            FROM dbo.__Personnel__ AS p
            OUTER APPLY
            (
                SELECT TOP (1) e.EjraDate, e.SodoorDate, e.Code, e.Vahed, e.Post, e.Job, e.EType
                FROM dbo.__PayEmpHokm__ AS e WHERE e.PrsId = p.Id
                ORDER BY CASE WHEN e.EjraDate IS NULL THEN 1 ELSE 0 END,
                         e.EjraDate DESC, e.SodoorDate DESC, e.Code DESC
            ) AS h
            LEFT JOIN dbo.__PayOrg__ AS org ON org.Code = h.Vahed
            LEFT JOIN dbo.__PayPost__ AS post ON post.Code = h.Post
            LEFT JOIN dbo.__PayJob__ AS job ON job.Code = h.Job
            LEFT JOIN dbo.__PayEmpType__ AS et ON et.Code = h.EType
            WHERE p.Id > 0 ORDER BY p.Family, p.Name, p.Code;
            """;
        var results = new List<TadbirPersonnelItem>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 15 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new TadbirPersonnelItem(
                reader.GetInt32(0), reader.IsDBNull(1) ? "" : reader.GetString(1).Trim(),
                reader.IsDBNull(2) ? "" : reader.GetString(2).Trim(),
                reader.IsDBNull(3) ? "" : reader.GetString(3).Trim(),
                reader.IsDBNull(4) ? null : reader.GetString(4).Trim(),
                reader.IsDBNull(5) ? null : reader.GetString(5).Trim(),
                reader.IsDBNull(6) ? null : reader.GetString(6).Trim(),
                !reader.IsDBNull(7) && reader.GetBoolean(7),
                reader.IsDBNull(8) ? null : reader.GetDateTime(8)));
        }
        return results;
    }

    public async Task<IReadOnlyList<TadbirPersonnelOrder>> GetOrdersAsync(int personId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenReadOnlyConnectionAsync(cancellationToken);
        const string sql = """
            SELECT e.Code, e.SodoorDate, e.EjraDate, org.Name,
                   COALESCE(post.Name, job.Name), job.Name, et.Name
            FROM dbo.__PayEmpHokm__ e
            LEFT JOIN dbo.__PayOrg__ org ON org.Code = e.Vahed
            LEFT JOIN dbo.__PayPost__ post ON post.Code = e.Post
            LEFT JOIN dbo.__PayJob__ job ON job.Code = e.Job
            LEFT JOIN dbo.__PayEmpType__ et ON et.Code = e.EType
            WHERE e.PrsId = @PersonId
            ORDER BY e.EjraDate DESC, e.SodoorDate DESC, e.Code DESC;
            """;
        var rows = new List<TadbirPersonnelOrder>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 15 };
        command.Parameters.AddWithValue("@PersonId", personId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new TadbirPersonnelOrder(reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetDateTime(1),
                reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                reader.IsDBNull(3) ? null : reader.GetString(3).Trim(),
                reader.IsDBNull(4) ? null : reader.GetString(4).Trim(),
                reader.IsDBNull(5) ? null : reader.GetString(5).Trim(),
                reader.IsDBNull(6) ? null : reader.GetString(6).Trim()));
        return rows;
    }

    public async Task<IReadOnlyList<TadbirPersonnelLeave>> GetLeaveAsync(int personId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenReadOnlyConnectionAsync(cancellationToken);
        const string sql = """
            SELECT StartDate, EndDate, KReason, TedadRooz, TedadSaat, KDesc
            FROM dbo.__PayEmpKarkardCardex__
            WHERE PrsId = @PersonId
            ORDER BY StartDate DESC, SabtDate DESC;
            """;
        var rows = new List<TadbirPersonnelLeave>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 15 };
        command.Parameters.AddWithValue("@PersonId", personId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new TadbirPersonnelLeave(
                reader.IsDBNull(0) ? null : reader.GetDateTime(0),
                reader.IsDBNull(1) ? null : reader.GetDateTime(1),
                reader.IsDBNull(2) ? null : reader.GetString(2).Trim(),
                reader.IsDBNull(3) ? null : Convert.ToDouble(reader.GetValue(3)),
                reader.IsDBNull(4) ? null : Convert.ToDouble(reader.GetValue(4)),
                reader.IsDBNull(5) ? null : reader.GetString(5).Trim()));
        return rows;
    }
}