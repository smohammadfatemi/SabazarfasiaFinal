using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmTadbirSyncTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Db(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task MappingRunAndItems_AreStampedAndIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        long runId;
        await using (var tenantOne = Db(database, 1))
        {
            var run = new CrmSyncRun { RequestedByUserId = "operator-one" };
            tenantOne.CrmSyncRuns.Add(run);
            await tenantOne.SaveChangesAsync();
            runId = run.Id;

            tenantOne.CrmExternalMappings.Add(new CrmExternalMapping
            {
                SourceSystem = "Tadbir",
                SourceEntityType = "Customer",
                ExternalPartition = "1",
                ExternalId = "450",
                TargetEntityType = "CrmCustomer",
                TargetEntityId = 12
            });
            tenantOne.CrmSyncItems.Add(new CrmSyncItem
            {
                SyncRunId = runId,
                SourceEntityType = "Customer",
                ExternalPartition = "1",
                ExternalId = "450",
                TargetEntityType = "CrmCustomer",
                TargetEntityId = 12,
                Status = CrmSyncItemStatus.Created
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = Db(database, 2))
        {
            tenantTwo.CrmSyncRuns.Add(new CrmSyncRun { RequestedByUserId = "operator-two" });
            await tenantTwo.SaveChangesAsync();
            Assert.Empty(await tenantTwo.CrmExternalMappings.ToListAsync());
            Assert.Empty(await tenantTwo.CrmSyncItems.ToListAsync());
        }

        await using var selected = Db(database, 1);
        Assert.Equal(1, Assert.Single(await selected.CrmExternalMappings.ToListAsync()).CompanyId);
        Assert.Equal(1, Assert.Single(await selected.CrmSyncRuns.ToListAsync()).CompanyId);
        Assert.Equal(1, Assert.Single(await selected.CrmSyncItems.ToListAsync()).CompanyId);
    }

    [Fact]
    public async Task NewSyncRecords_AreStampedWithActiveCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 7);
        var run = new CrmSyncRun { CompanyId = 999, RequestedByUserId = "operator" };
        db.CrmSyncRuns.Add(run);
        await db.SaveChangesAsync();

        var mapping = new CrmExternalMapping
        {
            CompanyId = 999,
            SourceEntityType = "Customer",
            ExternalPartition = "1",
            ExternalId = "450",
            TargetEntityType = "CrmCustomer",
            TargetEntityId = 12
        };
        var item = new CrmSyncItem
        {
            CompanyId = 999,
            SyncRunId = run.Id,
            SourceEntityType = "Customer",
            ExternalPartition = "1",
            ExternalId = "450",
            TargetEntityType = "CrmCustomer"
        };
        db.CrmExternalMappings.Add(mapping);
        db.CrmSyncItems.Add(item);
        await db.SaveChangesAsync();

        Assert.Equal(7, run.CompanyId);
        Assert.Equal(7, mapping.CompanyId);
        Assert.Equal(7, item.CompanyId);
    }

    [Fact]
    public void ForeignCompanySyncMappingUpdate_IsRejected()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CrmExternalMapping
        {
            Id = 22,
            CompanyId = 9,
            SourceEntityType = "Customer",
            ExternalPartition = "1",
            ExternalId = "450",
            TargetEntityType = "CrmCustomer",
            TargetEntityId = 12
        };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.TargetEntityId).CurrentValue = 13;
        db.Entry(foreign).Property(x => x.TargetEntityId).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void MissingCompanyScope_BlocksSyncWrites()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), null);
        db.CrmSyncRuns.Add(new CrmSyncRun { RequestedByUserId = "operator" });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Empty(db.CrmSyncRuns.ToList());
    }
}
