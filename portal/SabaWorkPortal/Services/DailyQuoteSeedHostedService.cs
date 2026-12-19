using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class DailyQuoteSeedHostedService(
    IServiceScopeFactory scopeFactory,
    IWebHostEnvironment environment,
    ILogger<DailyQuoteSeedHostedService> logger) : BackgroundService
{
    private sealed record SeedRow(string SourceId, string Text, string Author, string Source, string SourceUrl, string Language);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SeedAsync(stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Daily quote seed import failed; it will retry in five minutes.");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private async Task SeedAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(environment.ContentRootPath, "Data", "Seeds", "daily-quotes.jsonl");
        if (!File.Exists(path))
        {
            logger.LogWarning("Daily quote seed file is not present at {SeedPath}.", path);
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var existing = await db.DailyQuotes.AsNoTracking()
            .Select(x => x.SourceId)
            .ToHashSetAsync(StringComparer.Ordinal, cancellationToken);

        var pending = new List<DailyQuoteEntry>(500);
        var imported = 0;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var line in await File.ReadAllLinesAsync(path, cancellationToken))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var row = JsonSerializer.Deserialize<SeedRow>(line, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (row is null || string.IsNullOrWhiteSpace(row.SourceId) ||
                string.IsNullOrWhiteSpace(row.Text) || !existing.Add(row.SourceId))
                continue;

            pending.Add(new DailyQuoteEntry
            {
                SourceId = row.SourceId,
                Text = row.Text.Trim(),
                Author = string.IsNullOrWhiteSpace(row.Author) ? "ناشناس" : row.Author.Trim(),
                SourceName = string.IsNullOrWhiteSpace(row.Source) ? "منبع ثبت‌شده" : row.Source.Trim(),
                SourceUrl = row.SourceUrl,
                Language = string.IsNullOrWhiteSpace(row.Language) ? "fa" : row.Language,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            });

            if (pending.Count >= 500)
            {
                db.DailyQuotes.AddRange(pending);
                await db.SaveChangesAsync(cancellationToken);
                imported += pending.Count;
                pending.Clear();
            }
        }

        if (pending.Count > 0)
        {
            db.DailyQuotes.AddRange(pending);
            await db.SaveChangesAsync(cancellationToken);
            imported += pending.Count;
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Daily quote library import completed. Added {ImportedCount}; active library size is {TotalCount}.",
            imported, await db.DailyQuotes.CountAsync(x => x.IsActive, cancellationToken));
    }
}
