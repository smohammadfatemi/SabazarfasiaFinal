using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class ExternalFinanceSourcePollingService(
    IServiceScopeFactory scopes,
    ILogger<ExternalFinanceSourcePollingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                var reader = scope.ServiceProvider.GetRequiredService<ExternalFinanceSourceReader>();
                var now = DateTime.UtcNow;
                var sources = await (
                    from connection in db.CompanyIntegrationConnections.IgnoreQueryFilters()
                    join company in db.Companies.IgnoreQueryFilters() on connection.CompanyId equals company.Id
                    where company.IsActive && connection.IsEnabled && connection.LastTestSucceeded == true
                        && (connection.Kind == CompanyIntegrationKind.SqlServerReadOnly || connection.Kind == CompanyIntegrationKind.RestApi)
                    orderby connection.CompanyId, connection.Id
                    select connection)
                    .Take(50).ToListAsync(stoppingToken);

                foreach (var source in sources)
                {
                    var interval = Math.Clamp(source.ReadIntervalSeconds, 5, 300);
                    if (source.LastReadAtUtc.HasValue &&
                        (now - source.LastReadAtUtc.Value).TotalSeconds < interval)
                        continue;

                    try
                    {
                        var result = await reader.ReadAsync(source, stoppingToken);
                        source.LastReadAtUtc = result.ReadAtUtc;
                        source.LastReadSucceeded = true;
                        source.LastReadRowCount = result.RowCount;
                        source.LastReadHash = result.Sha256;
                        var documents = result.Periods.Sum(x => x.DocumentCount);
                        var lines = result.Periods.Sum(x => x.LineCount);
                        source.LastReadSummary = $"{result.Periods.Count} دوره، {documents:N0} سند، {lines:N0} ردیف؛ فقط خواندن";
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception exception)
                    {
                        source.LastReadAtUtc = DateTime.UtcNow;
                        source.LastReadSucceeded = false;
                        source.LastReadRowCount = 0;
                        source.LastReadHash = null;
                        source.LastReadSummary = exception.GetBaseException().Message;
                        if (source.LastReadSummary.Length > 600)
                            source.LastReadSummary = source.LastReadSummary[..600];
                        logger.LogWarning(exception, "Read-only financial source polling failed for connection {ConnectionId} in company {CompanyId}.", source.Id, source.CompanyId);
                    }

                    source.UpdatedAtUtc = DateTime.UtcNow;
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "External finance source polling cycle failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}