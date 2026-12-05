using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmCampaignTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string name, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task CampaignQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var first = CreateContext(database, 11))
        {
            first.CrmCampaigns.Add(new CrmCampaign { TargetGroupId = 1, Name = "Campaign A", CreatedByUserId = "u1" });
            await first.SaveChangesAsync();
        }
        await using (var second = CreateContext(database, 22))
        {
            second.CrmCampaigns.Add(new CrmCampaign { TargetGroupId = 1, Name = "Campaign B", CreatedByUserId = "u2" });
            await second.SaveChangesAsync();
        }
        await using var selected = CreateContext(database, 11);
        var campaigns = await selected.CrmCampaigns.AsNoTracking().ToListAsync();
        Assert.Single(campaigns);
        Assert.Equal("Campaign A", campaigns[0].Name);
        Assert.Equal(11, campaigns[0].CompanyId);
    }

    [Fact]
    public async Task CampaignWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 6);
        var campaign = new CrmCampaign { CompanyId = 999, TargetGroupId = 2, Name = "Tenant campaign", CreatedByUserId = "owner" };
        db.CrmCampaigns.Add(campaign);
        await db.SaveChangesAsync();
        Assert.Equal(6, campaign.CompanyId);
    }

    [Fact]
    public void CampaignUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 6);
        var foreign = new CrmCampaign { Id = 5, CompanyId = 7, TargetGroupId = 1, Name = "Foreign", CreatedByUserId = "owner" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Name).CurrentValue = "Changed";
        db.Entry(foreign).Property(x => x.Name).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksCampaignWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 4))
        {
            tenant.CrmCampaigns.Add(new CrmCampaign { TargetGroupId = 1, Name = "Tenant four", CreatedByUserId = "owner" });
            await tenant.SaveChangesAsync();
        }
        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.CrmCampaigns.AsNoTracking().ToListAsync());
        noTenant.CrmCampaigns.Add(new CrmCampaign { TargetGroupId = 1, Name = "No tenant", CreatedByUserId = "owner" });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}
