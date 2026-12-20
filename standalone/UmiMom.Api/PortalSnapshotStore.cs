using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

public sealed record PortalSnapshotStoreResult(
    int ProfileId,
    int TableCount,
    int SavedTables,
    int UnchangedTables,
    int TotalRows,
    int TruncatedTables,
    string SnapshotHash,
    DateTime ImportedAtUtc);

public static class UmiMomPortalSnapshotStore
{
    public static async Task<PortalSnapshotStoreResult> StoreAsync(
        UmiMomDbContext db,
        JsonElement snapshot,
        CancellationToken cancellationToken)
    {
        if (!snapshot.TryGetProperty("tables", out var tables) || tables.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Portal snapshot must contain a tables object.", nameof(snapshot));

        var profile = await db.ExternalConnectorProfiles
            .SingleOrDefaultAsync(x => x.Provider == "PORTAL_INTERNAL", cancellationToken);

        if (profile is null)
        {
            profile = new ExternalConnectorProfile
            {
                Name = "__PORTAL_INTERNAL_SNAPSHOT__",
                Provider = "PORTAL_INTERNAL",
                ServerName = "INTERNAL",
                DatabaseName = "SabaWorkPortal",
                DefaultSchema = "dbo",
                SecretReference = "PORTAL_INTERNAL",
                AllowedObjectsJson = "[]",
                Enabled = false
            };
            db.ExternalConnectorProfiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
        }

        var saved = 0;
        var unchanged = 0;
        var totalRows = 0;
        var truncatedTables = 0;
        var importedAt = DateTime.UtcNow;

        foreach (var table in tables.EnumerateObject())
        {
            if (table.Value.ValueKind != JsonValueKind.Object ||
                !table.Value.TryGetProperty("rows", out var rows) ||
                rows.ValueKind != JsonValueKind.Array)
                continue;

            // Page imports must be stored independently. The source total is metadata,
            // not the number of rows physically persisted in this snapshot record.
            var hasPageNumber = table.Value.TryGetProperty("page", out var pageValue);
            var parsedPage = 0;
            var hasValidPageNumber = hasPageNumber && pageValue.ValueKind == JsonValueKind.Number &&
                                     pageValue.TryGetInt32(out parsedPage) && parsedPage > 0;
            if (hasPageNumber && !hasValidPageNumber)
                throw new ArgumentException($"Page number for '{table.Name}' must be a positive integer.", nameof(snapshot));
            var pageNumber = hasValidPageNumber ? parsedPage : 0;

            var targetKey = pageNumber > 0 ? $"{table.Name}#page:{pageNumber}" : table.Name;
            if (targetKey.Length > 180)
                throw new ArgumentException($"Snapshot target key for '{table.Name}' exceeds 180 characters.", nameof(snapshot));

            var rowsJson = rows.GetRawText();
            var rowCount = table.Value.TryGetProperty("totalCount", out var totalCountValue) &&
                           totalCountValue.TryGetInt32(out var reportedTotal)
                ? reportedTotal
                : rows.GetArrayLength();
            totalRows += rowCount;

            var isTruncated = table.Value.TryGetProperty("truncated", out var truncated) &&
                truncated.ValueKind == JsonValueKind.True;
            if (isTruncated) truncatedTables++;

            var columns = rowCount > 0 && rows[0].ValueKind == JsonValueKind.Object
                ? rows[0].EnumerateObject().Select(x => x.Name).ToArray()
                : Array.Empty<string>();
            var columnsJson = JsonSerializer.Serialize(columns);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rowsJson)));

            var latestHash = await db.ExternalDataSnapshots.AsNoTracking()
                .Where(x => x.ConnectorProfileId == profile.Id &&
                            x.SourceSchema == "PORTAL" &&
                            x.TargetKey == targetKey)
                .OrderByDescending(x => x.ImportedAtUtc)
                .Select(x => x.SnapshotHash)
                .FirstOrDefaultAsync(cancellationToken);

            if (string.Equals(latestHash, hash, StringComparison.OrdinalIgnoreCase))
            {
                unchanged++;
                continue;
            }

            db.ExternalDataSnapshots.Add(new ExternalDataSnapshot
            {
                ConnectorProfileId = profile.Id,
                SourceSchema = "PORTAL",
                SourceTable = table.Name,
                TargetKey = targetKey,
                Truncated = isTruncated,
                RequestedColumnsJson = columnsJson,
                RowCount = rowCount,
                RowsJson = rowsJson,
                SnapshotHash = hash,
                ImportedAtUtc = importedAt
            });
            saved++;
        }

        profile.LastTestedAtUtc = importedAt;
        await db.SaveChangesAsync(cancellationToken);

        var overallHash = snapshot.TryGetProperty("snapshotHash", out var snapshotHash) &&
                          snapshotHash.ValueKind == JsonValueKind.String
            ? snapshotHash.GetString() ?? string.Empty
            : string.Empty;

        return new PortalSnapshotStoreResult(
            profile.Id,
            tables.EnumerateObject().Count(),
            saved,
            unchanged,
            totalRows,
            truncatedTables,
            overallHash,
            importedAt);
    }
}
