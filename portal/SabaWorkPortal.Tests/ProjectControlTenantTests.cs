using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProjectControlTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName).Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task ProjectControlEntities_AreStampedWithSelectedCompanyAndFiltered()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyOne = CreateContext(database, 1))
        {
            companyOne.ProjectPhases.Add(new ProjectPhase { CompanyId = 99, ProjectId = 10, Name = "Design", OwnerUserId = "u1" });
            companyOne.ProjectMilestones.Add(new ProjectMilestone { CompanyId = 99, ProjectId = 10, Title = "Gate 1", OwnerUserId = "u1" });
            companyOne.ProjectRisks.Add(new ProjectRisk { CompanyId = 99, ProjectId = 10, Title = "Risk 1", OwnerUserId = "u1" });
            companyOne.ProjectBaselines.Add(new ProjectBaseline { CompanyId = 99, ProjectId = 10, Version = 1, Name = "Baseline", CreatedByUserId = "u1" });
            companyOne.ProjectProgressReports.Add(new ProjectProgressReport { CompanyId = 99, ProjectId = 10, ReportedByUserId = "u1" });
            await companyOne.SaveChangesAsync();

            Assert.All(new[] {
                companyOne.ProjectPhases.Local.Single().CompanyId,
                companyOne.ProjectMilestones.Local.Single().CompanyId,
                companyOne.ProjectRisks.Local.Single().CompanyId,
                companyOne.ProjectBaselines.Local.Single().CompanyId,
                companyOne.ProjectProgressReports.Local.Single().CompanyId
            }, companyId => Assert.Equal(1, companyId));
        }

        await using (var companyTwo = CreateContext(database, 2))
        {
            Assert.Empty(await companyTwo.ProjectPhases.ToListAsync());
            Assert.Empty(await companyTwo.ProjectMilestones.ToListAsync());
            Assert.Empty(await companyTwo.ProjectRisks.ToListAsync());
            Assert.Empty(await companyTwo.ProjectBaselines.ToListAsync());
            Assert.Empty(await companyTwo.ProjectProgressReports.ToListAsync());
        }

        await using var selected = CreateContext(database, 1);
        Assert.Single(await selected.ProjectPhases.ToListAsync());
        Assert.Single(await selected.ProjectMilestones.ToListAsync());
        Assert.Single(await selected.ProjectRisks.ToListAsync());
        Assert.Single(await selected.ProjectBaselines.ToListAsync());
        Assert.Single(await selected.ProjectProgressReports.ToListAsync());
    }

    [Fact]
    public void ProjectControlEntity_CrossCompanyUpdateIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var phase = new ProjectPhase { Id = 5, CompanyId = 1, ProjectId = 10, Name = "Foreign phase", OwnerUserId = "u1" };
        db.Attach(phase);
        db.Entry(phase).Property(x => x.Name).CurrentValue = "Tampered";
        db.Entry(phase).Property(x => x.Name).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void MissingCompanyScope_BlocksProjectControlWrites()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.ProjectRisks.Add(new ProjectRisk { CompanyId = 1, ProjectId = 10, Title = "Risk", OwnerUserId = "u1" });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }
}
