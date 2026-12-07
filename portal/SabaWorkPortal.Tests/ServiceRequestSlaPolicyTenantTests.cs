using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ServiceRequestSlaPolicyTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task PolicyQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenantOne = CreateContext(database, 1))
        {
            tenantOne.ServiceRequestSlaPolicies.Add(new ServiceRequestSlaPolicy
            {
                Priority = TicketPriority.فوری,
                FirstResponseTargetMinutes = 30,
                ResolutionTargetMinutes = 120,
                UpdatedByUserId = "admin-1"
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = CreateContext(database, 2))
        {
            tenantTwo.ServiceRequestSlaPolicies.Add(new ServiceRequestSlaPolicy
            {
                Priority = TicketPriority.فوری,
                FirstResponseTargetMinutes = 60,
                ResolutionTargetMinutes = 240,
                UpdatedByUserId = "admin-2"
            });
            await tenantTwo.SaveChangesAsync();
        }

        await using var selected = CreateContext(database, 1);
        var policies = await selected.ServiceRequestSlaPolicies.AsNoTracking().ToListAsync();

        Assert.Single(policies);
        Assert.Equal(30, policies[0].FirstResponseTargetMinutes);
        Assert.Equal(1, policies[0].CompanyId);
    }

    [Fact]
    public async Task PolicyWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var policy = new ServiceRequestSlaPolicy
        {
            CompanyId = 999,
            Priority = TicketPriority.فوری,
            FirstResponseTargetMinutes = 15,
            ResolutionTargetMinutes = 90,
            UpdatedByUserId = "admin-7"
        };

        db.ServiceRequestSlaPolicies.Add(policy);
        await db.SaveChangesAsync();

        Assert.Equal(7, policy.CompanyId);
    }

    [Fact]
    public void PolicyUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new ServiceRequestSlaPolicy
        {
            Id = 12,
            CompanyId = 9,
            Priority = TicketPriority.فوری,
            FirstResponseTargetMinutes = 15,
            ResolutionTargetMinutes = 90,
            UpdatedByUserId = "foreign-admin"
        };

        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.ResolutionTargetMinutes).CurrentValue = 120;
        db.Entry(foreign).Property(x => x.ResolutionTargetMinutes).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksPolicyWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            tenant.ServiceRequestSlaPolicies.Add(new ServiceRequestSlaPolicy
            {
                Priority = TicketPriority.فوری,
                FirstResponseTargetMinutes = 20,
                ResolutionTargetMinutes = 100,
                UpdatedByUserId = "admin-3"
            });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.ServiceRequestSlaPolicies.AsNoTracking().ToListAsync());

        noTenant.ServiceRequestSlaPolicies.Add(new ServiceRequestSlaPolicy
        {
            Priority = TicketPriority.فوری,
            FirstResponseTargetMinutes = 20,
            ResolutionTargetMinutes = 100,
            UpdatedByUserId = "admin"
        });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}