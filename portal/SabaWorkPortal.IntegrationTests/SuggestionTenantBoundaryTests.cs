using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class SuggestionTenantBoundaryTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to the disposable SQL Server integration database.");

    private static int NewCompanyId() => RandomNumberGenerator.GetInt32(1_000_000, 2_000_000_000);

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task SuggestionsAreCompanyScopedAndRejectCrossCompanyInsert()
    {
        var companyA = NewCompanyId();
        var companyB = NewCompanyId();
        var trackingCode = "SP-TEST-" + Guid.NewGuid().ToString("N");

        try
        {
            await using (var companyAContext = CreateContext(companyA))
            {
                companyAContext.EmployeeSuggestions.Add(new EmployeeSuggestion
                {
                    CompanyId = companyA,
                    TrackingCode = trackingCode,
                    Title = "کاهش ضایعات مواد اولیه",
                    ProblemStatement = "در مرحله برش بخشی از مواد اولیه بدون استفاده باقی می‌ماند.",
                    ProposedSolution = "بهینه‌سازی الگوی برش و ثبت علت ضایعات در هر سفارش تولید.",
                    Category = SuggestionCategory.MaterialsAndWaste,
                    IsAnonymousToReviewers = true,
                    SubmittedByUserId = "integration-test-user",
                    LastUpdatedByUserId = "integration-test-user",
                    Events =
                    {
                        new SuggestionEvent
                        {
                            CompanyId = companyA,
                            ActorUserId = "integration-test-user",
                            EventType = "Submitted"
                        }
                    }
                });
                await companyAContext.SaveChangesAsync();
            }

            await using (var companyBContext = CreateContext(companyB))
            {
                Assert.Equal(0, await companyBContext.EmployeeSuggestions.CountAsync());
                var crossTenantVisible = await companyBContext.EmployeeSuggestions
                    .IgnoreQueryFilters().SingleAsync(x => x.TrackingCode == trackingCode);
                Assert.True(crossTenantVisible.IsAnonymousToReviewers);

                companyBContext.EmployeeSuggestions.Add(new EmployeeSuggestion
                {
                    CompanyId = companyA,
                    TrackingCode = "SP-CROSS-" + Guid.NewGuid().ToString("N"),
                    Title = "Cross tenant attempt",
                    ProblemStatement = "This row must never be written to another tenant.",
                    ProposedSolution = "Reject the operation at the DbContext tenant boundary.",
                    Category = SuggestionCategory.Quality,
                    SubmittedByUserId = "integration-test-user",
                    LastUpdatedByUserId = "integration-test-user"
                });

                await Assert.ThrowsAsync<InvalidOperationException>(() => companyBContext.SaveChangesAsync());
            }

            await using (var companyAContext = CreateContext(companyA))
                Assert.Equal(1, await companyAContext.EmployeeSuggestions.CountAsync(x => x.TrackingCode == trackingCode));
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [EmployeeSuggestions] WHERE [CompanyId] = {companyA};");
        }
    }
}
