using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalBackupScheduleHostedServiceTests
{
    [Fact]
    public async Task ManualFileBackups_CreateValidArchives_ExcludeSecrets_AndApplyRetention()
    {
        var root = Path.Combine(Path.GetTempPath(), "SabaBackupTests", Guid.NewGuid().ToString("N"));
        var content = Path.Combine(root, "site");
        var backup = Path.Combine(root, "backup");
        var logs = Path.Combine(root, "source-logs");
        var docs = Path.Combine(root, "source-docs");
        Directory.CreateDirectory(content);
        Directory.CreateDirectory(logs);
        Directory.CreateDirectory(docs);
        await File.WriteAllTextAsync(Path.Combine(content, "Portal.dll"), "application");
        await File.WriteAllTextAsync(Path.Combine(content, "appsettings.Production.json"), "{secret}");
        await File.WriteAllTextAsync(Path.Combine(logs, "portal.log"), "log");
        await File.WriteAllTextAsync(Path.Combine(docs, "readme.txt"), "document");
        await File.WriteAllTextAsync(Path.Combine(docs, "image.png"), "not included");

        try
        {
            var values = new Dictionary<string, string?>
            {
                ["Backup:Root"] = backup,
                ["Backup:LogsPath"] = logs,
                ["Backup:TextDocumentsPath"] = docs,
                ["Backup:RetentionDays:Application"] = "1"
            };
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
            using var services = new ServiceCollection().BuildServiceProvider();
            var scheduler = new PortalBackupScheduleHostedService(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                new TestHostEnvironment(content),
                NullLogger<PortalBackupScheduleHostedService>.Instance);

            var appFolder = Path.Combine(backup, "Application");
            Directory.CreateDirectory(appFolder);
            var expired = Path.Combine(appFolder, "expired.zip");
            await File.WriteAllTextAsync(expired, "old");
            File.SetLastWriteTimeUtc(expired, DateTime.UtcNow.AddDays(-2));

            var schedules = Enum.GetValues<PortalBackupKind>()
                .Select(kind => new PortalBackupSchedule(kind, kind == PortalBackupKind.Logs, "Daily", 1, new TimeOnly(2, 0)))
                .ToArray();
            await scheduler.SaveSchedulesAsync(schedules);
            Assert.Equal(4, (await scheduler.ReadSchedulesAsync()).Count);

            await scheduler.RunManualAsync(PortalBackupKind.Application);
            await scheduler.RunManualAsync(PortalBackupKind.Logs);
            await scheduler.RunManualAsync(PortalBackupKind.TextDocuments);

            var history = await scheduler.ReadHistoryAsync();
            Assert.Equal(3, history.Count);
            Assert.False(File.Exists(expired));
            Assert.All(history, item =>
            {
                Assert.True(item.Succeeded);
                Assert.True(File.Exists(item.Artifact));
                Assert.Equal(64, item.Sha256?.Length);
                using var stream = File.OpenRead(item.Artifact!);
                Assert.Equal(item.Sha256, Convert.ToHexString(SHA256.HashData(stream)));
            });

            var appRun = Assert.Single(history, x => x.Kind == PortalBackupKind.Application);
            using (var archive = ZipFile.OpenRead(appRun.Artifact!))
            {
                Assert.Contains(archive.Entries, x => x.FullName == "Portal.dll");
                Assert.DoesNotContain(archive.Entries, x => x.FullName.Contains("appsettings", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(archive.Entries, x => x.FullName.StartsWith("App_Data/Backup/", StringComparison.OrdinalIgnoreCase));
            }

            var logRun = Assert.Single(history, x => x.Kind == PortalBackupKind.Logs);
            using (var archive = ZipFile.OpenRead(logRun.Artifact!))
                Assert.Contains(archive.Entries, x => x.FullName == "portal.log");

            var docsRun = Assert.Single(history, x => x.Kind == PortalBackupKind.TextDocuments);
            using (var archive = ZipFile.OpenRead(docsRun.Artifact!))
            {
                Assert.Contains(archive.Entries, x => x.FullName == "readme.txt");
                Assert.DoesNotContain(archive.Entries, x => x.FullName == "image.png");
            }
        }
        finally
        {
            try { Directory.Delete(root, true); } catch { }
        }
    }

    [Fact]
    public async Task Backup_IsBlockedAndRecorded_WhenFreeSpaceIsBelowConfiguredMinimum()
    {
        var root = Path.Combine(Path.GetTempPath(), "SabaBackupLowSpace", Guid.NewGuid().ToString("N"));
        var content = Path.Combine(root, "site");
        var backup = Path.Combine(root, "backup");
        Directory.CreateDirectory(content);
        await File.WriteAllTextAsync(Path.Combine(content, "Portal.dll"), "application");

        try
        {
            var values = new Dictionary<string, string?>
            {
                ["Backup:Root"] = backup,
                ["Backup:MinimumFreeSpaceMb"] = "1048576"
            };
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
            using var services = new ServiceCollection().BuildServiceProvider();
            var scheduler = new PortalBackupScheduleHostedService(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                new TestHostEnvironment(content),
                NullLogger<PortalBackupScheduleHostedService>.Instance);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => scheduler.RunManualAsync(PortalBackupKind.Application));

            var run = Assert.Single(await scheduler.ReadHistoryAsync());
            Assert.False(run.Succeeded);
            Assert.Contains("Insufficient free space", run.Error);
            Assert.Null(run.Artifact);
        }
        finally
        {
            try { Directory.Delete(root, true); } catch { }
        }
    }

    private sealed class TestHostEnvironment(string contentRoot) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "SabaWorkPortal.Tests";
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(contentRoot);
    }
}