using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public sealed class ActivityLogArchiveService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ActivityLogArchiveService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var archived = await ArchiveOldActivityAsync(stoppingToken);
                if (archived > 0) logger.LogInformation("Archived {Count} activity records to the separate audit archive.", archived);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogError(exception, "Activity log archival failed; active records were retained unless the archive transaction committed."); }

            try { await Task.Delay(TimeSpan.FromHours(24), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    private async Task<int> ArchiveOldActivityAsync(CancellationToken cancellationToken)
    {
        var retentionDays = Math.Clamp(configuration.GetValue("AuditLogs:ArchiveAfterDays", 180), 30, 3650);
        var batchSize = Math.Clamp(configuration.GetValue("AuditLogs:BatchSize", 1000), 100, 10000);
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var totalArchived = 0;

        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var moved = await db.Database.SqlQuery<int>($"""
DECLARE @Batch TABLE
(
    Id bigint NOT NULL PRIMARY KEY,
    CompanyId int NOT NULL,
    UserId nvarchar(max) NOT NULL,
    ActionKey nvarchar(max) NOT NULL,
    PreviousValue nvarchar(max) NULL,
    NewValue nvarchar(max) NULL,
    Description nvarchar(max) NOT NULL,
    EntityType nvarchar(max) NULL,
    EntityId nvarchar(max) NULL,
    OccurredAt datetime2 NOT NULL
);

INSERT INTO @Batch (Id, CompanyId, UserId, ActionKey, PreviousValue, NewValue, Description, EntityType, EntityId, OccurredAt)
SELECT TOP ({batchSize}) Id, CompanyId, UserId, ActionKey, PreviousValue, NewValue, Description, EntityType, EntityId, OccurredAt
FROM dbo.ActivityLogs WITH (UPDLOCK, READPAST, ROWLOCK)
WHERE OccurredAt < {cutoff}
ORDER BY OccurredAt, Id;

INSERT INTO dbo.ActivityLogArchives
    (OriginalActivityLogId, CompanyId, UserId, ActionKey, PreviousValue, NewValue, Description, EntityType, EntityId, OccurredAt, ArchivedAtUtc)
SELECT b.Id, b.CompanyId, b.UserId, b.ActionKey, b.PreviousValue, b.NewValue, b.Description,
       b.EntityType, b.EntityId, b.OccurredAt, SYSUTCDATETIME()
FROM @Batch AS b
WHERE NOT EXISTS (SELECT 1 FROM dbo.ActivityLogArchives AS a WHERE a.OriginalActivityLogId = b.Id);

DELETE activeLog
FROM dbo.ActivityLogs AS activeLog
INNER JOIN @Batch AS b ON b.Id = activeLog.Id;

SELECT COUNT(*) AS [Value] FROM @Batch;
""").SingleAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            if (moved == 0) break;
            totalArchived += moved;
        }

        return totalArchived;
    }
}
