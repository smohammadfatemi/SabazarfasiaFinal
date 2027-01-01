using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class WorkflowTenantIsolationTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public async Task WorkflowDefinitionsAndStages_AreScopedToCurrentCompany()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;

        await using (var companyA = new PortalDbContext(options, new Scope(5)))
        {
            var definition = new WorkflowDefinition
            {
                CompanyId = 5, WorkflowKey = "purchase-approval", Name = "Purchase approval",
                Version = 1, IsPublished = true, CreatedByUserId = "user-a"
            };
            companyA.WorkflowDefinitions.Add(definition);
            await companyA.SaveChangesAsync();
            companyA.WorkflowStages.Add(new WorkflowStage
            {
                CompanyId = 5, DefinitionId = definition.Id, StageKey = "review",
                Name = "Review", Sequence = 1, IsStart = true
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyB = new PortalDbContext(options, new Scope(6)))
        {
            companyB.WorkflowDefinitions.Add(new WorkflowDefinition
            {
                CompanyId = 6, WorkflowKey = "purchase-approval", Name = "Other company",
                Version = 1, IsPublished = true, CreatedByUserId = "user-b"
            });
            await companyB.SaveChangesAsync();
        }

        await using var current = new PortalDbContext(options, new Scope(5));
        Assert.Single(await current.WorkflowDefinitions.ToListAsync());
        Assert.Single(await current.WorkflowStages.ToListAsync());
        Assert.All(await current.WorkflowDefinitions.ToListAsync(), x => Assert.Equal(5, x.CompanyId));
    }
}
