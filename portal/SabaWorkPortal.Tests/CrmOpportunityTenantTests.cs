using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmOpportunityTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(databaseName).Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task OpportunityQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var one = CreateContext(database, 1))
        {
            var customer = new CrmCustomer { Name = "Customer one", OwnerUserId = "owner-1" };
            one.CrmCustomers.Add(customer);
            await one.SaveChangesAsync();
            one.CrmOpportunities.Add(new CrmOpportunity { CustomerId = customer.Id, Title = "Opportunity one", OwnerUserId = "owner-1" });
            await one.SaveChangesAsync();
        }
        await using (var two = CreateContext(database, 2))
        {
            var customer = new CrmCustomer { Name = "Customer two", OwnerUserId = "owner-2" };
            two.CrmCustomers.Add(customer);
            await two.SaveChangesAsync();
            two.CrmOpportunities.Add(new CrmOpportunity { CustomerId = customer.Id, Title = "Opportunity two", OwnerUserId = "owner-2" });
            await two.SaveChangesAsync();
        }
        await using var selected = CreateContext(database, 1);
        var rows = await selected.CrmOpportunities.AsNoTracking().ToListAsync();
        Assert.Single(rows);
        Assert.Equal("Opportunity one", rows[0].Title);
        Assert.Equal(1, rows[0].CompanyId);
    }

    [Fact]
    public async Task OpportunityWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var opportunity = new CrmOpportunity { CompanyId = 999, CustomerId = 15, Title = "Tenant-safe opportunity", OwnerUserId = "sales-user" };
        db.CrmOpportunities.Add(opportunity);
        await db.SaveChangesAsync();
        Assert.Equal(7, opportunity.CompanyId);
    }

    [Fact]
    public void OpportunityUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CrmOpportunity { Id = 12, CompanyId = 9, CustomerId = 2, Title = "Foreign opportunity", OwnerUserId = "foreign-owner" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Title).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.Title).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksOpportunityWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            tenant.CrmOpportunities.Add(new CrmOpportunity { CustomerId = 1, Title = "Tenant three", OwnerUserId = "owner" });
            await tenant.SaveChangesAsync();
        }
        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.CrmOpportunities.AsNoTracking().ToListAsync());
        noTenant.CrmOpportunities.Add(new CrmOpportunity { CustomerId = 1, Title = "No tenant", OwnerUserId = "owner" });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}
