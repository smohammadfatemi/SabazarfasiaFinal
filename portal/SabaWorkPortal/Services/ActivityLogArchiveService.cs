using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class ActivityLogArchiveService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ActivityLogArchiveService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var archived = await ArchiveOldActivityAsync(stoppingToken);
                if (archived > 0)
                    logger.LogInformation("Archived {Count} activity records to the separate audit archive.", archived);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Activity log archival failed; active records were retained unless the archive transaction committed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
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
            var batch = await db.ActivityLogs.IgnoreQueryFilters()
                .Where(x => x.OccurredAt < cutoff)
                .OrderBy(x => x.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                break;
            }

            var sourceIds = batch.Select(x => x.Id).ToArray();
            var alreadyArchived = await db.ActivityLogArchives.IgnoreQueryFilters()
                .Where(x => sourceIds.Contains(x.OriginalActivityLogId))
                .Select(x => x.OriginalActivityLogId)
                .ToHashSetAsync(cancellationToken);
            var archivedAt = DateTime.UtcNow;

            foreach (var item in batch.Where(x => !alreadyArchived.Contains(x.Id)))
            {
                db.ActivityLogArchives.Add(new PortalActivityLogArchive
                {
                    OriginalActivityLogId = item.Id,
                    CompanyId = item.CompanyId,
                    UserId = item.UserId,
                    ActionKey = item.ActionKey,
                    PreviousValue = item.PreviousValue,
                    NewValue = item.NewValue,
                    Description = item.Description,
                    EntityType = item.EntityType,
                    EntityId = item.EntityId,
                    OccurredAt = item.OccurredAt,
                    ArchivedAtUtc = archivedAt
                });
            }

            db.ActivityLogs.RemoveRange(batch);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            totalArchived += batch.Count;
        }

        return totalArchived;
    }
}
