using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public enum PortalBackupKind { Database, Application, Logs, TextDocuments }
public sealed record PortalBackupSchedule(PortalBackupKind Kind, bool Enabled, string Frequency, int Interval, TimeOnly RunAt);
public sealed record PortalBackupRun(PortalBackupKind Kind, DateTimeOffset StartedAtUtc, DateTimeOffset FinishedAtUtc, bool Succeeded, string? Artifact, string? Sha256, string? Error);

public sealed class PortalBackupScheduleHostedService(
    IServiceScopeFactory scopes, IConfiguration configuration, IHostEnvironment environment,
    ILogger<PortalBackupScheduleHostedService> logger) : BackgroundService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _stateDir = Path.Combine(environment.ContentRootPath, "App_Data", "Backup");
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true };
    private static readonly PortalBackupKind[] Kinds = Enum.GetValues<PortalBackupKind>();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Directory.CreateDirectory(_stateDir);
        var history = await ReadHistoryAsync(stoppingToken);
        var lastRun = history.Where(x => x.Succeeded).GroupBy(x => x.Kind).ToDictionary(g => g.Key, g => DateOnly.FromDateTime(g.Max(x => x.StartedAtUtc).ToLocalTime().DateTime));
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var schedules = await ReadSchedulesAsync(stoppingToken);
                var now = DateTimeOffset.Now;
                foreach (var schedule in schedules.Where(x => x.Enabled && x.Interval > 0))
                {
                    if (!Due(schedule, now, lastRun)) continue;
                    if (!await _gate.WaitAsync(0, stoppingToken)) break;
                    try { await RunBackupAsync(schedule.Kind, stoppingToken); lastRun[schedule.Kind] = DateOnly.FromDateTime(now.DateTime); }
                    finally { _gate.Release(); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Backup scheduler cycle failed"); }
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    private static bool Due(PortalBackupSchedule s, DateTimeOffset now, Dictionary<PortalBackupKind, DateOnly> last)
    {
        var date = DateOnly.FromDateTime(now.DateTime);
        if (now.TimeOfDay < s.RunAt.ToTimeSpan() || last.GetValueOrDefault(s.Kind) == date) return false;
        return s.Frequency switch
        {
            "Daily" => date.DayNumber % s.Interval == 0,
            "Weekly" => (date.DayNumber / 7) % s.Interval == 0 && now.DayOfWeek == DayOfWeek.Monday,
            "Monthly" => date.Day == 1 && ((date.Year * 12 + date.Month) % s.Interval == 0),
            _ => false
        };
    }

    public async Task<IReadOnlyList<PortalBackupSchedule>> ReadSchedulesAsync(CancellationToken ct = default)
    {
        var path = Path.Combine(_stateDir, "schedules.json");
        if (!File.Exists(path)) return Kinds.Select(k => new PortalBackupSchedule(k, false, "Daily", 1, new TimeOnly(2, 0))).ToArray();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<PortalBackupSchedule>>(stream, _json, ct) ?? [];
    }

    public async Task SaveSchedulesAsync(IReadOnlyList<PortalBackupSchedule> schedules, CancellationToken ct = default)
    {
        if (schedules.Count != 4 || schedules.Select(x => x.Kind).Distinct().Count() != 4 ||
            schedules.Any(x => x.Interval is < 1 or > 31 || x.Frequency is not ("Daily" or "Weekly" or "Monthly")))
            throw new InvalidOperationException("برنامه زمان‌بندی نامعتبر است.");
        Directory.CreateDirectory(_stateDir);
        var path = Path.Combine(_stateDir, "schedules.json");
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp)) await JsonSerializer.SerializeAsync(stream, schedules, _json, ct);
        File.Move(temp, path, true);
    }

    public async Task<IReadOnlyList<PortalBackupRun>> ReadHistoryAsync(CancellationToken ct = default)
    {
        var path = Path.Combine(_stateDir, "history.jsonl");
        if (!File.Exists(path)) return [];
        var result = new List<PortalBackupRun>();
        foreach (var line in await File.ReadAllLinesAsync(path, ct))
            try { var item = JsonSerializer.Deserialize<PortalBackupRun>(line); if (item is not null) result.Add(item); } catch (JsonException) { }
        return result.OrderByDescending(x => x.StartedAtUtc).Take(100).ToArray();
    }

    public async Task RunManualAsync(PortalBackupKind kind, CancellationToken ct = default)
    {
        if (!await _gate.WaitAsync(0, ct)) throw new InvalidOperationException("یک عملیات پشتیبان‌گیری در حال اجراست.");
        try { await RunBackupAsync(kind, ct); } finally { _gate.Release(); }
    }

    private async Task RunBackupAsync(PortalBackupKind kind, CancellationToken ct)
    {
        var started = DateTimeOffset.UtcNow;
        string? artifact = null, hash = null, error = null;
        try
        {
            var root = Path.GetFullPath(configuration["Backup:Root"] ?? @"E:\SabaWorkPortal_Backups");
            var folder = Path.Combine(root, kind.ToString());
            var driveRoot = Path.GetPathRoot(root);
            if (string.IsNullOrWhiteSpace(driveRoot)) throw new IOException("Backup root has no drive root.");
            var minimumFreeMb = Math.Clamp(configuration.GetValue<long?>("Backup:MinimumFreeSpaceMb") ?? 1024L, 1L, 1048576L);
            var availableBytes = new DriveInfo(driveRoot).AvailableFreeSpace;
            var requiredBytes = minimumFreeMb * 1024L * 1024L;
            if (availableBytes < requiredBytes)
            {
                logger.LogCritical("Backup blocked for {Kind}: free space {AvailableBytes} bytes is below configured minimum {RequiredBytes} bytes on {DriveRoot}.", kind, availableBytes, requiredBytes, driveRoot);
                throw new IOException($"Insufficient free space on backup volume. Available={availableBytes}; Required={requiredBytes}.");
            }
            Directory.CreateDirectory(folder);
            var stamp = started.ToString("yyyyMMdd-HHmmss");
            switch (kind)
            {
                case PortalBackupKind.Database:
                    await using (var scope = scopes.CreateAsyncScope())
                    {
                        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                        var conn = db.Database.GetDbConnection();
                        var cs = new SqlConnectionStringBuilder(conn.ConnectionString);
                        if (string.IsNullOrWhiteSpace(cs.InitialCatalog)) throw new InvalidOperationException("نام پایگاه داده در اتصال مشخص نیست.");
                        artifact = Path.Combine(folder, $"{stamp}.bak");
                        await using var sql = new SqlConnection(conn.ConnectionString);
                        await sql.OpenAsync(ct);
                        var safeDb = "[" + cs.InitialCatalog.Replace("]", "]]") + "]";
                        var safePath = artifact.Replace("'", "''");
                        await using var cmd = sql.CreateCommand();
                        cmd.CommandTimeout = 0;
                        cmd.CommandText = $"BACKUP DATABASE {safeDb} TO DISK = N'{safePath}' WITH COPY_ONLY, COMPRESSION, CHECKSUM, INIT";
                        await cmd.ExecuteNonQueryAsync(ct);
                    }
                    break;
                case PortalBackupKind.Application:
                    artifact = Path.Combine(folder, $"{stamp}.zip");
                    await ZipDirectoryAsync(environment.ContentRootPath, artifact, ct, new[] { "bin", "obj", "App_Data/Backup", "appsettings", "Logs/", "Documents/" });
                    break;
                case PortalBackupKind.Logs:
                    artifact = Path.Combine(folder, $"{stamp}.zip");
                    await ZipDirectoryAsync(configuration["Backup:LogsPath"] ?? Path.Combine(environment.ContentRootPath, "Logs"), artifact, ct, []);
                    break;
                case PortalBackupKind.TextDocuments:
                    artifact = Path.Combine(folder, $"{stamp}.zip");
                    await ZipTextFilesAsync(configuration["Backup:TextDocumentsPath"] ?? Path.Combine(environment.ContentRootPath, "Documents"), artifact, ct);
                    break;
            }
            if (string.IsNullOrWhiteSpace(artifact) || !File.Exists(artifact)) throw new IOException();
            await using var file = File.OpenRead(artifact);
            hash = Convert.ToHexString(await SHA256.HashDataAsync(file, ct));
            var retentionDays = Math.Clamp(configuration.GetValue<int?>("Backup:RetentionDays:" + kind) ?? 30, 1, 3650);
            foreach (var oldFile in Directory.EnumerateFiles(folder).Where(x => !string.Equals(x, artifact, StringComparison.OrdinalIgnoreCase) && File.GetLastWriteTimeUtc(x) < DateTime.UtcNow.AddDays(-retentionDays)))
                File.Delete(oldFile);
        }
        catch (Exception ex) { error = ex.Message; logger.LogError(ex, "Backup failed for {Kind}", kind); }
        var run = new PortalBackupRun(kind, started, DateTimeOffset.UtcNow, error is null, artifact, hash, error);
        Directory.CreateDirectory(_stateDir);
        await File.AppendAllTextAsync(Path.Combine(_stateDir, "history.jsonl"), JsonSerializer.Serialize(run) + Environment.NewLine, ct);
        if (error is not null) throw new InvalidOperationException($"پشتیبان‌گیری {kind} ناموفق بود: {error}");
    }

    private static IEnumerable<string> EnumerateSafeFiles(string root)
    {
        var pending = new Stack<string>(); pending.Push(Path.GetFullPath(root));
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                var attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
                if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry); else yield return entry;
            }
        }
    }

    private static async Task ZipDirectoryAsync(string source, string destination, CancellationToken ct, string[] exclusions)
    {
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
        await using var output = File.Create(destination);
        using var zip = new ZipArchive(output, ZipArchiveMode.Create);
        var root = Path.GetFullPath(source) + Path.DirectorySeparatorChar;
        foreach (var file in EnumerateSafeFiles(source))
        {
            ct.ThrowIfCancellationRequested();
            var full = Path.GetFullPath(file);
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || (File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) continue;
            var rel = Path.GetRelativePath(source, full).Replace('\\', '/');
            if (exclusions.Any(x => rel.StartsWith(x, StringComparison.OrdinalIgnoreCase))) continue;
            zip.CreateEntryFromFile(full, rel, CompressionLevel.Optimal);
        }
        await output.FlushAsync(ct);
    }

    private static async Task ZipTextFilesAsync(string source, string destination, CancellationToken ct)
    {
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".txt", ".csv", ".log", ".md", ".json", ".xml" };
        await using var output = File.Create(destination);
        using var zip = new ZipArchive(output, ZipArchiveMode.Create);
        foreach (var file in EnumerateSafeFiles(source))
        {
            ct.ThrowIfCancellationRequested();
            if (!allowed.Contains(Path.GetExtension(file)) || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
            zip.CreateEntryFromFile(file, Path.GetRelativePath(source, file).Replace('\\', '/'), CompressionLevel.Optimal);
        }
        await output.FlushAsync(ct);
    }
}
