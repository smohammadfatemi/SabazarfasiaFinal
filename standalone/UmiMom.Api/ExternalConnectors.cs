using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class ExternalConnectorProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "SQLSERVER";
    public string ServerName { get; set; } = "";
    public string DatabaseName { get; set; } = "";
    public string DefaultSchema { get; set; } = "dbo";
    public string SecretReference { get; set; } = "";
    public string AllowedObjectsJson { get; set; } = "[]";
    public bool Enabled { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastTestedAtUtc { get; set; }
}

public sealed class ExternalDataSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int ConnectorProfileId { get; set; }
    public string SourceSchema { get; set; } = "";
    public string SourceTable { get; set; } = "";
    public string? TargetKey { get; set; }
    public bool Truncated { get; set; }
    public string RequestedColumnsJson { get; set; } = "[]";
    public int RowCount { get; set; }
    public string RowsJson { get; set; } = "[]";
    public string SnapshotHash { get; set; } = "";
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public ExternalConnectorProfile? ConnectorProfile { get; set; }
}

public sealed record ConnectorAllowedObject(string Schema, string Table, string KeyColumn, string[] Columns);
public sealed record ConnectorProfileCreateRequest(string? Name, string? Provider, string? ServerName,
    string? DatabaseName, string? DefaultSchema, string? SecretReference, string? AllowedObjectsJson);
public sealed record ConnectorImportRequest(string? Schema, string? Table, string[]? Columns, int RowLimit = 500, string? TargetKey = null);

public sealed class ExternalConnectorProfileConfiguration : IEntityTypeConfiguration<ExternalConnectorProfile>
{
    public void Configure(EntityTypeBuilder<ExternalConnectorProfile> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Provider).HasMaxLength(20).IsRequired();
        b.Property(x => x.ServerName).HasMaxLength(256).IsRequired();
        b.Property(x => x.DatabaseName).HasMaxLength(128).IsRequired();
        b.Property(x => x.DefaultSchema).HasMaxLength(128).IsRequired();
        b.Property(x => x.SecretReference).HasMaxLength(100).IsRequired();
        b.Property(x => x.AllowedObjectsJson).HasColumnType("TEXT").IsRequired();
    }
}

public sealed class ExternalDataSnapshotConfiguration : IEntityTypeConfiguration<ExternalDataSnapshot>
{
    public void Configure(EntityTypeBuilder<ExternalDataSnapshot> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne(x => x.ConnectorProfile).WithMany().HasForeignKey(x => x.ConnectorProfileId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ConnectorProfileId, x.ImportedAtUtc });
        b.Property(x => x.SourceSchema).HasMaxLength(128).IsRequired();
        b.Property(x => x.SourceTable).HasMaxLength(128).IsRequired();
        b.Property(x => x.TargetKey).HasMaxLength(180);
        b.Property(x => x.Truncated).IsRequired();
        b.HasIndex(x => new { x.ConnectorProfileId, x.TargetKey, x.ImportedAtUtc });
        b.Property(x => x.RequestedColumnsJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.RowsJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.SnapshotHash).HasMaxLength(64).IsRequired();
    }
}

public sealed class SqlServerReadOnlyConnector(IConfiguration configuration)
{
    private static readonly Regex IdentifierPattern = new("^[A-Za-z_][A-Za-z0-9_#$]{0,127}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SecretPattern = new("^UMIMOM_CONNECTOR_[A-Z0-9_]{1,70}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static IReadOnlyList<ConnectorAllowedObject> ParseAndValidateAllowedObjects(string json)
    {
        List<ConnectorAllowedObject>? objects;
        try { objects = JsonSerializer.Deserialize<List<ConnectorAllowedObject>>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
        catch (JsonException ex) { throw new ArgumentException("Allowed-object list is not valid JSON.", nameof(json), ex); }
        if (objects is null || objects.Count == 0 || objects.Count > 100)
            throw new ArgumentException("At least one and at most 100 allowed objects are required.", nameof(json));
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in objects)
        {
            ValidateIdentifier(item.Schema, "schema");
            ValidateIdentifier(item.Table, "table");
            ValidateIdentifier(item.KeyColumn, "key column");
            if (item.Columns is null || item.Columns.Length == 0 || item.Columns.Length > 100)
                throw new ArgumentException($"Allowed columns are required for {item.Schema}.{item.Table}.");
            foreach (var column in item.Columns) ValidateIdentifier(column, "column");
            if (!item.Columns.Contains(item.KeyColumn, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"Key column must be included in the allowlist for {item.Schema}.{item.Table}.");
            if (item.Columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != item.Columns.Length)
                throw new ArgumentException($"Duplicate column in allowlist for {item.Schema}.{item.Table}.");
            if (!keys.Add($"{item.Schema}.{item.Table}"))
                throw new ArgumentException($"Duplicate allowed object {item.Schema}.{item.Table}.");
        }
        return objects;
    }

    public static void ValidateSecretReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference) || !SecretPattern.IsMatch(reference))
            throw new ArgumentException("Secret reference must be an environment variable named UMIMOM_CONNECTOR_... .");
    }

    public static void ValidateIdentifier(string? value, string label = "identifier")
    {
        if (string.IsNullOrWhiteSpace(value) || !IdentifierPattern.IsMatch(value))
            throw new ArgumentException($"Invalid SQL identifier for {label}.");
    }

    private SqlConnection CreateConnection(ExternalConnectorProfile profile)
    {
        ValidateSecretReference(profile.SecretReference);
        var raw = configuration[profile.SecretReference] ?? Environment.GetEnvironmentVariable(profile.SecretReference);
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException($"Secret environment variable {profile.SecretReference} is not configured.");
        var builder = new SqlConnectionStringBuilder(raw)
        {
            Encrypt = true,
            TrustServerCertificate = false,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = 10,
            PersistSecurityInfo = false,
            MultipleActiveResultSets = false,
            ApplicationName = "UMI-MOM-ReadOnlyConnector"
        };
        if (!string.Equals(builder.InitialCatalog, profile.DatabaseName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Secret connection string database does not match the saved profile.");
        if (!string.Equals(builder.DataSource, profile.ServerName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Secret connection string server does not match the saved profile.");
        return new SqlConnection(builder.ConnectionString);
    }

    public async Task<object> TestAsync(ExternalConnectorProfile profile, CancellationToken ct)
    {
        if (!profile.Enabled) throw new InvalidOperationException("Connector profile is disabled.");
        var allowed = ParseAndValidateAllowedObjects(profile.AllowedObjectsJson);
        await using var connection = CreateConnection(profile);
        await connection.OpenAsync(ct);
        await EnsureReadOnlyPermissionsAsync(connection, allowed, ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DB_NAME(), CONVERT(nvarchar(256), SERVERPROPERTY('ServerName'))";
        command.CommandTimeout = 10;
        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return new
        {
            serverName = reader.IsDBNull(1) ? profile.ServerName : reader.GetString(1),
            databaseName = reader.GetString(0),
            provider = "SQLSERVER",
            readOnlyPermissionsConfirmedForAllowedObjects = true,
            queryMode = "SELECT_ONLY"
        };
    }

    public async Task<ExternalDataSnapshot> ImportAsync(ExternalConnectorProfile profile,
        ConnectorImportRequest request, CancellationToken ct)
    {
        if (!profile.Enabled) throw new InvalidOperationException("Connector profile is disabled.");
        if (request.RowLimit is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(request.RowLimit), "Row limit must be between 1 and 1000.");
        if (!string.IsNullOrWhiteSpace(request.TargetKey) && !UmiMomSnapshotDatasetKeys.IsAllowed(request.TargetKey.Trim()))
            throw new ArgumentException("Target dataset is not supported.", nameof(request.TargetKey));
        var allowed = ParseAndValidateAllowedObjects(profile.AllowedObjectsJson);
        var item = allowed.SingleOrDefault(x =>
            string.Equals(x.Schema, request.Schema, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.Table, request.Table, StringComparison.OrdinalIgnoreCase));
        if (item is null) throw new UnauthorizedAccessException("Requested table is not allowlisted.");
        if (request.Columns is null || request.Columns.Length == 0 ||
            request.Columns.Any(c => !item.Columns.Contains(c, StringComparer.OrdinalIgnoreCase)))
            throw new UnauthorizedAccessException("Requested columns are not allowlisted.");
        if (request.Columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != request.Columns.Length)
            throw new ArgumentException("Duplicate requested columns are not allowed.");
        if (!request.Columns.Contains(item.KeyColumn, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("The allowlisted key column must be included to preserve row identity.");

        await using var connection = CreateConnection(profile);
        await connection.OpenAsync(ct);
        await EnsureReadOnlyPermissionsAsync(connection, [item], ct);

        var selectedColumns = string.Join(", ", request.Columns.Select(QuoteIdentifier));
        var sql = $"SELECT TOP (@take) {selectedColumns} FROM {QuoteIdentifier(item.Schema)}.{QuoteIdentifier(item.Table)} ORDER BY {QuoteIdentifier(item.KeyColumn)}";
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@take", SqlDbType.Int) { Value = request.RowLimit });
        await using var reader = await command.ExecuteReaderAsync(ct);
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync(ct))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = NormalizeValue(reader.GetValue(i));
            rows.Add(row);
        }
        var rowsJson = JsonSerializer.Serialize(rows);
        if (Encoding.UTF8.GetByteCount(rowsJson) > 5_000_000)
            throw new InvalidOperationException("Imported snapshot exceeds the 5 MB limit; reduce the row limit or selected columns.");
        var columnsJson = JsonSerializer.Serialize(request.Columns);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rowsJson)));
        return new ExternalDataSnapshot
        {
            ConnectorProfileId = profile.Id,
            SourceSchema = item.Schema,
            SourceTable = item.Table,
            TargetKey = string.IsNullOrWhiteSpace(request.TargetKey) ? null : request.TargetKey.Trim(),
            Truncated = rows.Count >= request.RowLimit,
            RequestedColumnsJson = columnsJson,
            RowCount = rows.Count,
            RowsJson = rowsJson,
            SnapshotHash = hash
        };
    }

    private static async Task EnsureReadOnlyPermissionsAsync(SqlConnection connection,
        IReadOnlyList<ConnectorAllowedObject> objects, CancellationToken ct)
    {
        const string databasePermissions = """
            SELECT
              ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'INSERT'), 0),
              ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'UPDATE'), 0),
              ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'DELETE'), 0),
              ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'ALTER'), 0),
              ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CONTROL'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'ALTER ANY SCHEMA'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE TABLE'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE PROCEDURE'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE VIEW'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE FUNCTION'), 0)
            """;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = databasePermissions;
            command.CommandTimeout = 10;
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
                for (var i = 0; i < reader.FieldCount; i++)
                    if (Convert.ToInt32(reader.GetValue(i)) > 0)
                        throw new UnauthorizedAccessException("The SQL login has database write/DDL permissions. Use a read-only SQL login.");
        }

        const string objectPermissions = """
            SELECT
              ISNULL(HAS_PERMS_BY_NAME(@objectName, 'OBJECT', 'INSERT'), 0),
              ISNULL(HAS_PERMS_BY_NAME(@objectName, 'OBJECT', 'UPDATE'), 0),
              ISNULL(HAS_PERMS_BY_NAME(@objectName, 'OBJECT', 'DELETE'), 0),
              ISNULL(HAS_PERMS_BY_NAME(@objectName, 'OBJECT', 'ALTER'), 0),
              ISNULL(HAS_PERMS_BY_NAME(@objectName, 'OBJECT', 'CONTROL'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(@schemaName, 'SCHEMA', 'ALTER'), 0)
              ,ISNULL(HAS_PERMS_BY_NAME(@schemaName, 'SCHEMA', 'CONTROL'), 0)
            """;
        foreach (var item in objects)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = objectPermissions;
            command.CommandTimeout = 10;
            command.Parameters.Add(new SqlParameter("@objectName", SqlDbType.NVarChar, 300) { Value = $"{item.Schema}.{item.Table}" });
            command.Parameters.Add(new SqlParameter("@schemaName", SqlDbType.NVarChar, 128) { Value = item.Schema });
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
                for (var i = 0; i < reader.FieldCount; i++)
                    if (Convert.ToInt32(reader.GetValue(i)) > 0)
                        throw new UnauthorizedAccessException($"The SQL login has write/DDL permissions on {item.Schema}.{item.Table}.");
        }
    }

    private static string QuoteIdentifier(string value) => $"[{value.Replace("]", "]]", StringComparison.Ordinal)}]";

    private static object? NormalizeValue(object value) => value switch
    {
        DBNull => null,
        byte[] bytes => Convert.ToBase64String(bytes),
        DateTime dateTime => dateTime.ToUniversalTime().ToString("O"),
        DateTimeOffset offset => offset.ToUniversalTime().ToString("O"),
        Guid guid => guid.ToString("D"),
        _ => value
    };
}

public static class ExternalConnectorEndpoints
{
    public static IEndpointRouteBuilder MapExternalConnectorEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/umi-mom/connectors", async (ConnectorProfileCreateRequest r,
            UmiMomDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Trim().Length > 100 ||
                !string.Equals(r.Provider, "SQLSERVER", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(r.ServerName) || r.ServerName.Length > 256 ||
                string.IsNullOrWhiteSpace(r.DatabaseName) || r.DatabaseName.Length > 128 ||
                string.IsNullOrWhiteSpace(r.DefaultSchema) || r.DefaultSchema.Length > 128)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["profile"] = ["نام، سرور، پایگاه داده، Schema و Provider معتبر الزامی هستند."] });
            try
            {
                SqlServerReadOnlyConnector.ValidateIdentifier(r.DefaultSchema, "default schema");
                SqlServerReadOnlyConnector.ValidateSecretReference(r.SecretReference);
                _ = SqlServerReadOnlyConnector.ParseAndValidateAllowedObjects(r.AllowedObjectsJson ?? "[]");
            }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
            var name = r.Name.Trim();
            if (await db.Set<ExternalConnectorProfile>().AnyAsync(x => x.Name == name, ct))
                return Results.Conflict(new { error = "connector_name_exists" });
            var profile = new ExternalConnectorProfile
            {
                Name = name, Provider = "SQLSERVER", ServerName = r.ServerName.Trim(),
                DatabaseName = r.DatabaseName.Trim(), DefaultSchema = r.DefaultSchema.Trim(),
                SecretReference = r.SecretReference!, AllowedObjectsJson = r.AllowedObjectsJson!
            };
            db.Add(profile); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/connectors/{profile.Id}",
                new { profile.Id, profile.Name, profile.Provider, profile.ServerName, profile.DatabaseName,
                    profile.DefaultSchema, profile.SecretReference, profile.Enabled, accessMode = "READ_ONLY" });
        });

        endpoints.MapGet("/api/umi-mom/connectors", async (UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<ExternalConnectorProfile>().AsNoTracking().Where(x => x.Provider != "PORTAL_INTERNAL")
                .OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Provider, x.ServerName,
                    x.DatabaseName, x.DefaultSchema, x.SecretReference, x.Enabled, x.CreatedAtUtc, x.LastTestedAtUtc,
                    accessMode = "READ_ONLY" }).ToListAsync(ct)));

        endpoints.MapPost("/api/umi-mom/connectors/{id:int}/test", async (int id,
            UmiMomDbContext db, SqlServerReadOnlyConnector connector, CancellationToken ct) =>
        {
            var profile = await db.Set<ExternalConnectorProfile>().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (profile is null) return Results.NotFound();
            if (profile.Provider == "PORTAL_INTERNAL") return Results.Forbid();
            try
            {
                var result = await connector.TestAsync(profile, ct);
                profile.LastTestedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                return Results.Ok(result);
            }
            catch (UnauthorizedAccessException ex) { return Results.Problem(ex.Message, statusCode: 403); }
            catch (InvalidOperationException ex) { return Results.Problem(ex.Message, statusCode: 422); }
            catch (SqlException ex) { return Results.Problem($"SQL Server connection failed: {ex.Number}", statusCode: 502); }
        });

        endpoints.MapPost("/api/umi-mom/connectors/{id:int}/import", async (int id,
            ConnectorImportRequest request, UmiMomDbContext db, SqlServerReadOnlyConnector connector, CancellationToken ct) =>
        {
            var profile = await db.Set<ExternalConnectorProfile>().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (profile is null) return Results.NotFound();
            if (profile.Provider == "PORTAL_INTERNAL") return Results.Forbid();
            try
            {
                var snapshot = await connector.ImportAsync(profile, request, ct);
                db.Add(snapshot); await db.SaveChangesAsync(ct);
                return Results.Created($"/api/umi-mom/connectors/{id}/snapshots/{snapshot.Id}",
                    new { snapshot.Id, snapshot.SourceSchema, snapshot.SourceTable, snapshot.TargetKey, snapshot.Truncated, snapshot.RowCount,
                        snapshot.SnapshotHash, snapshot.ImportedAtUtc, accessMode = "READ_ONLY" });
            }
            catch (UnauthorizedAccessException ex) { return Results.Problem(ex.Message, statusCode: 403); }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return Results.Problem(ex.Message, statusCode: 422); }
            catch (SqlException ex) { return Results.Problem($"SQL Server import failed: {ex.Number}", statusCode: 502); }
        });

        endpoints.MapGet("/api/umi-mom/connectors/{id:int}/snapshots", async (int id,
            UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<ExternalDataSnapshot>().AsNoTracking().Where(x => x.ConnectorProfileId == id)
                .OrderByDescending(x => x.ImportedAtUtc).Take(100)
                .Select(x => new { x.Id, x.SourceSchema, x.SourceTable, x.RequestedColumnsJson, x.RowCount,
                    x.TargetKey, x.Truncated, x.SnapshotHash, x.ImportedAtUtc }).ToListAsync(ct)));
        endpoints.MapGet("/api/umi-mom/connectors/{id:int}/snapshots/{snapshotId:guid}", async (int id, Guid snapshotId,
            UmiMomDbContext db, CancellationToken ct) =>
        {
            var snapshot = await db.Set<ExternalDataSnapshot>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.ConnectorProfileId == id && x.Id == snapshotId, ct);
            if (snapshot is null) return Results.NotFound();
            using var rows = JsonDocument.Parse(snapshot.RowsJson);
            return Results.Ok(new { snapshot.Id, snapshot.SourceSchema, snapshot.SourceTable, snapshot.TargetKey, snapshot.Truncated,
                snapshot.RequestedColumnsJson, snapshot.RowCount, snapshot.SnapshotHash,
                snapshot.ImportedAtUtc, rows = rows.RootElement.Clone() });

        });

        endpoints.MapGet("/api/umi-mom/connectors/{id:int}/bundle", async (int id,
            UmiMomDbContext db, CancellationToken ct) =>
        {
            var profile = await db.Set<ExternalConnectorProfile>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id, ct);
            if (profile is null) return Results.NotFound();
            if (profile.Provider == "PORTAL_INTERNAL") return Results.Forbid();

            var snapshots = await db.Set<ExternalDataSnapshot>().AsNoTracking()
                .Where(x => x.ConnectorProfileId == id && x.TargetKey != null && x.TargetKey != "")
                .OrderByDescending(x => x.ImportedAtUtc)
                .ToListAsync(ct);
            var latest = snapshots
                .GroupBy(x => x.TargetKey!, StringComparer.Ordinal)
                .Select(group => group.First())
                .Where(x => UmiMomSnapshotDatasetKeys.IsAllowed(x.TargetKey))
                .OrderBy(x => x.TargetKey, StringComparer.Ordinal)
                .ToList();

            var tables = new Dictionary<string, object>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var snapshot in latest)
            {
                using var rows = JsonDocument.Parse(snapshot.RowsJson);
                tables[snapshot.TargetKey!] = new
                {
                    count = snapshot.RowCount,
                    truncated = snapshot.Truncated,
                    rows = rows.RootElement.Clone()
                };
                counts[snapshot.TargetKey!] = snapshot.RowCount;
            }

            var hashSource = string.Join("|", latest.Select(x => $"{x.TargetKey}:{x.SnapshotHash}"));
            var snapshotHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hashSource)));
            var importedAt = latest.Count > 0 ? latest.Max(x => x.ImportedAtUtc) : DateTime.UtcNow;
            return Results.Ok(new
            {
                source = profile.Name,
                generatedAtUtc = importedAt,
                snapshotHash,
                tableCount = tables.Count,
                totalRows = counts.Values.Sum(),
                truncatedTables = latest.Count(x => x.Truncated),
                companyId = (int?)null,
                counts,
                tables
            });
        });

        return endpoints;

    }
}
