using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CorrespondenceTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope { public int? CompanyId { get; } = companyId; }
    private static PortalDbContext CreateContext(string name, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new TestCompanyScope(companyId));

    [Fact]
    public async Task QueryFilter_IsolatesCompanies()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var one = CreateContext(name, 1))
        {
            one.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-ONE", Subject = "نامه شرکت یک", Counterparty = "طرف اول", CreatedByUserId = "u1" });
            await one.SaveChangesAsync();
        }
        await using (var two = CreateContext(name, 2))
        {
            two.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-TWO", Subject = "نامه شرکت دو", Counterparty = "طرف دوم", CreatedByUserId = "u2" });
            await two.SaveChangesAsync();
        }
        await using var selected = CreateContext(name, 1);
        var rows = await selected.CorrespondenceRecords.AsNoTracking().ToListAsync();
        Assert.Single(rows);
        Assert.Equal("COR-ONE", rows[0].TrackingNumber);
        Assert.Equal(1, rows[0].CompanyId);
    }

    [Fact]
    public async Task Writes_AreStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var item = new CorrespondenceRecord { CompanyId = 999, TrackingNumber = "COR-STAMP", Subject = "ثبت امن", Counterparty = "واحد آزمایش", CreatedByUserId = "u" };
        db.CorrespondenceRecords.Add(item);
        await db.SaveChangesAsync();
        Assert.Equal(7, item.CompanyId);
    }

    [Fact]
    public void ForeignCompanyUpdate_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CorrespondenceRecord { Id = 12, CompanyId = 9, TrackingNumber = "COR-FOREIGN", Subject = "نامه خارجی", Counterparty = "طرف خارجی", CreatedByUserId = "u" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Subject).CurrentValue = "دستکاری";
        db.Entry(foreign).Property(x => x.Subject).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksWrites()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(name, 3))
        {
            tenant.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-THREE", Subject = "نامه سوم", Counterparty = "طرف سوم", CreatedByUserId = "u" });
            await tenant.SaveChangesAsync();
        }
        await using var noTenant = CreateContext(name, null);
        Assert.Empty(await noTenant.CorrespondenceRecords.AsNoTracking().ToListAsync());
        noTenant.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-NO-TENANT", Subject = "نباید ثبت شود", Counterparty = "طرف", CreatedByUserId = "u" });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}