using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SuggestionTenantPersistenceTests
{
    private sealed class FixedCompanyScope(int companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new PortalDbContext(options, new FixedCompanyScope(companyId));
    }

    [Fact]
    public async Task SuggestionAggregate_IsTenantFiltered_AndAddedRowsAreStampedToActiveCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using (var writer = CreateContext(databaseName, 7))
        {
            writer.Companies.Add(new Company
            {
                Id = 7,
                Name = "شرکت آزمون",
                Code = "TEST-7",
                IsActive = true
            });

            var suggestion = new EmployeeSuggestion
            {
                Id = 100,
                CompanyId = 999,
                TrackingCode = "SUG-100",
                Title = "کاهش ضایعات",
                ProblemStatement = "شرح مسئله",
                ProposedSolution = "راهکار پیشنهادی",
                SubmittedByUserId = "submitter-1",
                LastUpdatedByUserId = "submitter-1"
            };
            writer.EmployeeSuggestions.Add(suggestion);
            writer.SuggestionEvents.Add(new SuggestionEvent
            {
                Id = 101, CompanyId = 999, SuggestionId = 100,
                ActorUserId = "submitter-1", EventType = "Submitted"
            });
            writer.SuggestionContributors.Add(new SuggestionContributor
            {
                Id = 102, CompanyId = 999, SuggestionId = 100, UserId = "submitter-1", IsPrimarySubmitter = true
            });
            writer.SuggestionReviewVotes.Add(new SuggestionReviewVote
            {
                Id = 103, CompanyId = 999, SuggestionId = 100, ReviewerUserId = "reviewer-1"
            });
            writer.SuggestionAttachments.Add(new SuggestionAttachment
            {
                Id = 104, CompanyId = 999, SuggestionId = 100,
                StorageKey = "storage-key-1", OriginalFileName = "evidence.pdf",
                ContentType = "application/pdf", Length = 10, Sha256 = new string('a', 64),
                UploadedByUserId = "submitter-1"
            });
            writer.SuggestionEffectivenessReviews.Add(new SuggestionEffectivenessReview
            {
                Id = 105, CompanyId = 999, SuggestionId = 100,
                ReviewPeriodMonths = 3, DueAtUtc = DateTime.UtcNow.AddMonths(3)
            });
            writer.CompanySuggestionPolicies.Add(new CompanySuggestionPolicy
            {
                Id = 106, CompanyId = 999, UpdatedByUserId = "admin-1"
            });

            await writer.SaveChangesAsync();

            Assert.Equal(7, suggestion.CompanyId);
            Assert.All(writer.SuggestionEvents.Local, row => Assert.Equal(7, row.CompanyId));
            Assert.All(writer.SuggestionContributors.Local, row => Assert.Equal(7, row.CompanyId));
            Assert.All(writer.SuggestionReviewVotes.Local, row => Assert.Equal(7, row.CompanyId));
            Assert.All(writer.SuggestionAttachments.Local, row => Assert.Equal(7, row.CompanyId));
            Assert.All(writer.SuggestionEffectivenessReviews.Local, row => Assert.Equal(7, row.CompanyId));
            Assert.All(writer.CompanySuggestionPolicies.Local, row => Assert.Equal(7, row.CompanyId));
        }

        await using (var sameTenant = CreateContext(databaseName, 7))
        {
            Assert.Single(await sameTenant.EmployeeSuggestions.ToListAsync());
            Assert.Single(await sameTenant.SuggestionEvents.ToListAsync());
            Assert.Single(await sameTenant.SuggestionContributors.ToListAsync());
            Assert.Single(await sameTenant.SuggestionReviewVotes.ToListAsync());
            Assert.Single(await sameTenant.SuggestionAttachments.ToListAsync());
            Assert.Single(await sameTenant.SuggestionEffectivenessReviews.ToListAsync());
            Assert.Single(await sameTenant.CompanySuggestionPolicies.ToListAsync());
        }

        await using (var otherTenant = CreateContext(databaseName, 8))
        {
            Assert.Empty(await otherTenant.EmployeeSuggestions.ToListAsync());
            Assert.Empty(await otherTenant.SuggestionEvents.ToListAsync());
            Assert.Empty(await otherTenant.SuggestionContributors.ToListAsync());
            Assert.Empty(await otherTenant.SuggestionReviewVotes.ToListAsync());
            Assert.Empty(await otherTenant.SuggestionAttachments.ToListAsync());
            Assert.Empty(await otherTenant.SuggestionEffectivenessReviews.ToListAsync());
            Assert.Empty(await otherTenant.CompanySuggestionPolicies.ToListAsync());
        }
    }

    [Fact]
    public async Task SuggestionRows_CannotBeUpdatedFromAnotherCompanyContext()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var suggestion = new EmployeeSuggestion
        {
            Id = 100,
            CompanyId = 8,
            TrackingCode = "SUG-100",
            Title = "عنوان",
            ProblemStatement = "مسئله",
            ProposedSolution = "راهکار",
            SubmittedByUserId = "submitter-1",
            LastUpdatedByUserId = "submitter-1"
        };

        db.Attach(suggestion);
        db.Entry(suggestion).Property(x => x.Title).IsModified = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task SuggestionChildForeignKeys_IncludeCompanyId()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var childTypes = new[]
        {
            typeof(SuggestionEvent),
            typeof(SuggestionContributor),
            typeof(SuggestionReviewVote),
            typeof(SuggestionAttachment),
            typeof(SuggestionEffectivenessReview)
        };

        foreach (var childType in childTypes)
        {
            var entityType = db.Model.FindEntityType(childType);
            Assert.NotNull(entityType);
            var relationship = Assert.Single(entityType!.GetForeignKeys()
                .Where(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(EmployeeSuggestion)));
            Assert.Equal(new[] { "CompanyId", "SuggestionId" }, relationship.Properties.Select(property => property.Name));
            Assert.Equal(new[] { "CompanyId", "Id" }, relationship.PrincipalKey.Properties.Select(property => property.Name));
        }
    }
}
