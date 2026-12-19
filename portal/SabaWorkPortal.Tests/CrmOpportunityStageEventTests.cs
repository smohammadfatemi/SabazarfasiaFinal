using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmOpportunityStageEventTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string name, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task Stage_Events_Are_Tenant_Scoped_And_Company_Is_Forced_On_Write()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var writer = Context(name, 12))
        {
            writer.CrmOpportunityStageEvents.Add(new CrmOpportunityStageEvent
            {
                CompanyId = 999,
                OpportunityId = 4,
                FromStage = null,
                ToStage = CrmOpportunityStage.Qualification,
                ChangedByUserId = "sales-user"
            });
            await writer.SaveChangesAsync();
            Assert.Equal(12, await writer.CrmOpportunityStageEvents.Select(x => x.CompanyId).SingleAsync());
        }

        await using var otherCompany = Context(name, 13);
        Assert.Empty(await otherCompany.CrmOpportunityStageEvents.ToListAsync());
    }

    [Fact]
    public async Task Stage_Events_Are_Append_Only()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var writer = Context(name, 12))
        {
            writer.CrmOpportunityStageEvents.Add(new CrmOpportunityStageEvent
            {
                OpportunityId = 4,
                FromStage = CrmOpportunityStage.Qualification,
                ToStage = CrmOpportunityStage.Proposal,
                ChangedByUserId = "sales-user"
            });
            await writer.SaveChangesAsync();
        }

        await using var editor = Context(name, 12);
        var evt = await editor.CrmOpportunityStageEvents.SingleAsync();
        evt.LossReason = "tamper";
        await Assert.ThrowsAsync<InvalidOperationException>(() => editor.SaveChangesAsync());
    }
}
