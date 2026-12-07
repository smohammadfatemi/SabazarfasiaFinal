using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using SabaWorkPortal.Pages.Correspondence;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CorrespondenceTenantTests
{
    private sealed class Scope(int? id) : ICompanyScope
    {
        public int? CompanyId { get; } = id;
    }

    private static PortalDbContext Db(string name, int? id)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(id));

    [Fact]
    public void TrackingNumber_UsesFortyCharactersAndAHighEntropySuffix()
    {
        var now = new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);
        var first = IndexModel.CreateTrackingNumber(now, Guid.NewGuid());
        var second = IndexModel.CreateTrackingNumber(now, Guid.NewGuid());
        Assert.Equal(40, first.Length);
        Assert.StartsWith("COR-20261207-", first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void StatusChanges_AreLimitedToCreatorAssigneeOrCompanyAdmin()
    {
        var record = new CorrespondenceRecord { CreatedByUserId = "creator", AssignedToUserId = "assignee" };
        Assert.True(IndexModel.CanManage(record, "creator", false));
        Assert.True(IndexModel.CanManage(record, "assignee", false));
        Assert.True(IndexModel.CanManage(record, "other", true));
        Assert.False(IndexModel.CanManage(record, "other", false));
    }

    [Fact]
    public async Task QueryFilter_IsolatesCompanies()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var a = Db(name, 1))
        {
            a.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-A", Subject = "A", Counterparty = "A", CreatedByUserId = "a" });
            await a.SaveChangesAsync();
        }
        await using (var b = Db(name, 2))
        {
            b.CorrespondenceRecords.Add(new() { TrackingNumber = "COR-B", Subject = "B", Counterparty = "B", CreatedByUserId = "b" });
            await b.SaveChangesAsync();
        }

        await using var read = Db(name, 1);
        var rows = await read.CorrespondenceRecords.ToListAsync();
        Assert.Single(rows);
        Assert.Equal("COR-A", rows[0].TrackingNumber);
    }

    [Fact]
    public async Task AddedRecord_IsStampedToCurrentCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 7);
        var item = new CorrespondenceRecord
        {
            CompanyId = 999, TrackingNumber = "COR-STAMP", Subject = "Test",
            Counterparty = "Vendor", CreatedByUserId = "u"
        };
        db.CorrespondenceRecords.Add(item);
        await db.SaveChangesAsync();
        Assert.Equal(7, item.CompanyId);
    }

    [Fact]
    public async Task MissingCompanyScope_BlocksWrites()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), null);
        db.CorrespondenceRecords.Add(new()
        {
            TrackingNumber = "COR-X", Subject = "Test", Counterparty = "Vendor", CreatedByUserId = "u"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task ConfidentialRecords_AreVisibleOnlyToCreatorOrAssignee()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var seed = Db(name, 4))
        {
            seed.CorrespondenceRecords.AddRange(
                new() { TrackingNumber = "PUBLIC", Subject = "Public", Counterparty = "Vendor", CreatedByUserId = "other" },
                new() { TrackingNumber = "OWNER", Subject = "Owner", Counterparty = "Vendor", CreatedByUserId = "user-a", IsConfidential = true },
                new() { TrackingNumber = "ASSIGNED", Subject = "Assigned", Counterparty = "Vendor", CreatedByUserId = "other", AssignedToUserId = "user-a", IsConfidential = true },
                new() { TrackingNumber = "PRIVATE", Subject = "Private", Counterparty = "Vendor", CreatedByUserId = "other", IsConfidential = true });
            await seed.SaveChangesAsync();
        }

        await using var reader = Db(name, 4);
        var visible = await reader.CorrespondenceRecords
            .Where(IndexModel.VisibilityFor("user-a"))
            .Select(x => x.TrackingNumber)
            .ToListAsync();

        Assert.Equal(3, visible.Count);
        Assert.Contains("PUBLIC", visible);
        Assert.Contains("OWNER", visible);
        Assert.Contains("ASSIGNED", visible);
        Assert.DoesNotContain("PRIVATE", visible);
    }
}