using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class SuggestionSlaReminderTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to the disposable SQL Server integration database.");

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task OverdueReviewAndDecisionRemindersAreSentOnceAndAudited()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var reviewerId = "sla-reviewer-" + suffix;
        int companyId;

        await using (var setup = CreateContext(null))
        {
            var company = new Company { Name = "SLA Integration " + suffix[..8], Code = "SLA-" + suffix[..12] };
            setup.Companies.Add(company);
            await setup.SaveChangesAsync();
            companyId = company.Id;
        }

        try
        {
            await using (var companyContext = CreateContext(companyId))
            {
                companyContext.CompanyMemberships.Add(new UserCompanyMembership
                {
                    CompanyId = companyId,
                    UserId = reviewerId,
                    Role = "HRManager",
                    IsActive = true
                });
                companyContext.EmployeeSuggestions.AddRange(
                    new EmployeeSuggestion
                    {
                        CompanyId = companyId,
                        TrackingCode = "SP-SLA-R-" + suffix[..12],
                        Title = "کاهش توقف خط تولید",
                        ProblemStatement = "توقف‌های کوتاه و تکرارشونده باعث کاهش خروجی خط می‌شوند.",
                        ProposedSolution = "ثبت علت توقف و تحلیل روزانه علل پرتکرار.",
                        Category = SuggestionCategory.Production,
                        SubmittedByUserId = "sla-submitter-" + suffix,
                        LastUpdatedByUserId = "sla-submitter-" + suffix,
                        Status = SuggestionStatus.Submitted,
                        ReviewDueAtUtc = DateTime.UtcNow.AddDays(-1)
                    },
                    new EmployeeSuggestion
                    {
                        CompanyId = companyId,
                        TrackingCode = "SP-SLA-D-" + suffix[..12],
                        Title = "کاهش زمان تصمیم‌گیری",
                        ProblemStatement = "پیشنهادهای در حال بررسی گاهی از مهلت تصمیم عبور می‌کنند.",
                        ProposedSolution = "تعیین مسئول و تصمیم‌گیری در جلسه کمیته بهبود.",
                        Category = SuggestionCategory.CostProductivity,
                        SubmittedByUserId = "sla-submitter-" + suffix,
                        LastUpdatedByUserId = "sla-submitter-" + suffix,
                        Status = SuggestionStatus.UnderReview,
                        DecisionDueAtUtc = DateTime.UtcNow.AddDays(-1)
                    });
                await companyContext.SaveChangesAsync();
            }

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Portal"] = ConnectionString
                })
                .Build();
            var service = new SuggestionSlaReminderHostedService(
                config, NullLogger<SuggestionSlaReminderHostedService>.Instance);

            Assert.Equal(2, await service.RunOnceAsync());
            Assert.Equal(0, await service.RunOnceAsync());

            await using var verify = CreateContext(companyId);
            Assert.Equal(2, await verify.Notifications.CountAsync(x => x.UserId == reviewerId));
            Assert.Equal(2, await verify.SuggestionEvents.CountAsync(x =>
                x.EventType == "SlaReviewOverdueNotified" || x.EventType == "SlaDecisionOverdueNotified"));
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [Notifications] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [EmployeeSuggestions] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CompanyMemberships] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [Companies] WHERE [Id] = {companyId};");
        }
    }
}
