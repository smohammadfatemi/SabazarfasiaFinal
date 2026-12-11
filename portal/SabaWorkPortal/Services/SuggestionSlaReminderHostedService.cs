using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class SuggestionSlaReminderHostedService(
    IConfiguration configuration,
    ILogger<SuggestionSlaReminderHostedService> logger) : BackgroundService
{
    private sealed class BackgroundCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var sent = await RunOnceAsync(stoppingToken);
                    if (sent > 0)
                        logger.LogInformation("Sent {Count} employee-suggestion SLA reminders.", sent);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Employee-suggestion SLA reminder cycle failed; it will retry.");
                }

                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("Portal");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogWarning("Suggestion SLA reminders are disabled because the Portal connection is not configured.");
            return 0;
        }

        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
            .Options;

        await using var catalog = new PortalDbContext(options, new BackgroundCompanyScope(null));
        var companyIds = await catalog.Companies.AsNoTracking()
            .Where(x => x.IsActive).Select(x => x.Id).ToListAsync(cancellationToken);

        var totalSent = 0;
        var now = DateTime.UtcNow;
        foreach (var companyId in companyIds)
        {
            await using var db = new PortalDbContext(options, new BackgroundCompanyScope(companyId));
            var recipients = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.IsActive
                    && (x.Role == "CompanyAdmin" || x.Role == "HRManager"))
                .Select(x => x.UserId).Distinct().ToListAsync(cancellationToken);
            if (recipients.Count == 0)
                continue;

            var overdueReviews = await db.EmployeeSuggestions
                .Include(x => x.Events)
                .Where(x => x.Status == SuggestionStatus.Submitted
                    && x.ReviewDueAtUtc != null && x.ReviewDueAtUtc < now
                    && !x.Events.Any(e => e.EventType == "SlaReviewOverdueNotified"))
                .ToListAsync(cancellationToken);

            var overdueDecisions = await db.EmployeeSuggestions
                .Include(x => x.Events)
                .Where(x => x.Status == SuggestionStatus.UnderReview
                    && x.DecisionDueAtUtc != null && x.DecisionDueAtUtc < now
                    && !x.Events.Any(e => e.EventType == "SlaDecisionOverdueNotified"))
                .ToListAsync(cancellationToken);

            foreach (var suggestion in overdueReviews)
            {
                foreach (var userId in recipients)
                    db.Notifications.Add(new PortalNotification
                    {
                        CompanyId = companyId,
                        UserId = userId,
                        Title = "مهلت بررسی پیشنهاد سپری شد",
                        Message = "مهلت بررسی پیشنهاد «" + suggestion.Title + "» با کد " + suggestion.TrackingCode + " به پایان رسیده است.",
                        Link = "/Suggestions",
                        CreatedAt = now
                    });
                suggestion.Events.Add(new SuggestionEvent
                {
                    CompanyId = companyId,
                    ActorUserId = "system",
                    EventType = "SlaReviewOverdueNotified",
                    Details = "یادآوری خودکار پایان مهلت بررسی برای مدیران شرکت ارسال شد.",
                    OccurredAtUtc = now
                });
                totalSent += recipients.Count;
            }

            foreach (var suggestion in overdueDecisions)
            {
                foreach (var userId in recipients)
                    db.Notifications.Add(new PortalNotification
                    {
                        CompanyId = companyId,
                        UserId = userId,
                        Title = "مهلت تصمیم‌گیری پیشنهاد سپری شد",
                        Message = "مهلت تصمیم‌گیری درباره پیشنهاد «" + suggestion.Title + "» با کد " + suggestion.TrackingCode + " به پایان رسیده است.",
                        Link = "/Suggestions",
                        CreatedAt = now
                    });
                suggestion.Events.Add(new SuggestionEvent
                {
                    CompanyId = companyId,
                    ActorUserId = "system",
                    EventType = "SlaDecisionOverdueNotified",
                    Details = "یادآوری خودکار پایان مهلت تصمیم‌گیری برای مدیران شرکت ارسال شد.",
                    OccurredAtUtc = now
                });
                totalSent += recipients.Count;
            }

            if (overdueReviews.Count > 0 || overdueDecisions.Count > 0)
                await db.SaveChangesAsync(cancellationToken);
        }

        return totalSent;
    }
}
