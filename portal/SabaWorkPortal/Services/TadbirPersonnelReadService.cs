using Microsoft.Data.SqlClient;

namespace SabaWorkPortal.Services;

public sealed record TadbirPersonnelItem(
    int TadbirPersonId,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string? Department,
    string? PositionTitle,
    string? EmploymentType,
    bool IsActive,
    DateTime? EmploymentEffectiveDate);

public sealed class TadbirPersonnelReadService(IConfiguration configuration)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration.GetConnectionString("TadbirPersonnel"));

    public async Task<IReadOnlyList<TadbirPersonnelItem>> GetPeopleAsync(CancellationToken cancellationToken = default)
    {
        var configured = configuration.GetConnectionString("TadbirPersonnel");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Tadbir personnel connection is not configured.");

        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "SABACOLL",
            Encrypt = true,
            TrustServerCertificate = false,
            ConnectTimeout = 5,
            ApplicationName = "SabaWorkPortal Personnel ReadOnly"
        };

        const string sql = """
            SELECT
                p.Id AS TadbirPersonId,
                CONVERT(varchar(32), p.Code) AS EmployeeNumber,
                p.Name AS FirstName,
                p.Family AS LastName,
                org.Name AS Department,
                COALESCE(post.Name, job.Name) AS PositionTitle,
                et.Name AS EmploymentType,
                CAST(CASE WHEN p.LRes <> -1 THEN 1 ELSE 0 END AS bit) AS IsActive,
                h.EjraDate AS EmploymentEffectiveDate
            FROM dbo.__Personnel__ AS p
            OUTER APPLY
            (
                SELECT TOP (1)
                    e.EjraDate, e.SodoorDate, e.Code, e.Vahed, e.Post, e.Job, e.EType
                FROM dbo.__PayEmpHokm__ AS e
                WHERE e.PrsId = p.Id
                ORDER BY
                    CASE WHEN e.EjraDate IS NULL THEN 1 ELSE 0 END,
                    e.EjraDate DESC,
                    e.SodoorDate DESC,
                    e.Code DESC
            ) AS h
            LEFT JOIN dbo.__PayOrg__ AS org ON org.Code = h.Vahed
            LEFT JOIN dbo.__PayPost__ AS post ON post.Code = h.Post
            LEFT JOIN dbo.__PayJob__ AS job ON job.Code = h.Job
            LEFT JOIN dbo.__PayEmpType__ AS et ON et.Code = h.EType
            WHERE p.Id > 0
            ORDER BY p.Family, p.Name, p.Code;
            """;

        var results = new List<TadbirPersonnelItem>();
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        const string permissionCheck = """
            SELECT
                IS_SRVROLEMEMBER('sysadmin'),
                IS_SRVROLEMEMBER('securityadmin'),
                IS_SRVROLEMEMBER('serveradmin'),
                IS_SRVROLEMEMBER('dbcreator'),
                IS_SRVROLEMEMBER('setupadmin'),
                IS_SRVROLEMEMBER('processadmin'),
                IS_SRVROLEMEMBER('diskadmin'),
                IS_SRVROLEMEMBER('bulkadmin'),
                IS_MEMBER('db_owner'),
                IS_MEMBER('db_datareader'),
                IS_MEMBER('db_datawriter'),
                IS_MEMBER('db_ddladmin'),
                IS_MEMBER('db_securityadmin'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__Personnel__', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpHokm__', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayOrg__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayOrg__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayOrg__', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayPost__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayPost__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayPost__', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayJob__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayJob__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayJob__', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpType__', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpType__', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.__PayEmpType__', 'OBJECT', 'DELETE');
            """;        await using (var permissionCommand = new SqlCommand(permissionCheck, connection))
        await using (var permissionReader = await permissionCommand.ExecuteReaderAsync(cancellationToken))
        {
            if (!await permissionReader.ReadAsync(cancellationToken))
                throw new InvalidOperationException("Unable to validate Tadbir SQL permissions.");
            for (var i = 0; i < permissionReader.FieldCount; i++)
            {
                if (!permissionReader.IsDBNull(i) && Convert.ToInt32(permissionReader.GetValue(i)) != 0)
                    throw new InvalidOperationException("Tadbir SQL account is too privileged for the personnel integration.");
            }
        }
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 15 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new TadbirPersonnelItem(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? "" : reader.GetString(1).Trim(),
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
}