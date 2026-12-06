using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CorrespondenceWorkflowTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string name, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    private static AdministrativeCorrespondenceEvent NewEvent(int companyId = 0) => new()
    {
        CompanyId = companyId,
        CorrespondenceId = 1,
        ActorUserId = "actor",
        EventType = "Referred",
        Description = "نامه به واحد مالی ارجاع شد"
    };

    [Fact]
    public async Task EventQueries_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var a = Context(database, 11))
        {
            a.AdministrativeCorrespondenceEvents.Add(NewEvent());
            await a.SaveChangesAsync();
        }
        await using (var b = Context(database, 22))
        {
            b.AdministrativeCorrespondenceEvents.Add(NewEvent());
            await b.SaveChangesAsync();
        }

        await using var selected = Context(database, 11);
        var events = await selected.AdministrativeCorrespondenceEvents.ToListAsync();
        Assert.Single(events);
        Assert.Equal(11, events[0].CompanyId);
    }

    [Fact]
    public async Task NewEvent_CompanyIdIsStampedFromActiveTenant()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), 33);
        var item = NewEvent(999);
        db.AdministrativeCorrespondenceEvents.Add(item);
        await db.SaveChangesAsync();
        Assert.Equal(33, item.CompanyId);
    }

    [Fact]
    public void CrossCompanyEventUpdate_IsRejected()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 44);
        var item = NewEvent(55);
        item.Id = 7;
        db.Attach(item);
        db.Entry(item).Property(x => x.Description).CurrentValue = "تغییر غیرمجاز";
        db.Entry(item).Property(x => x.Description).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingTenantScope_BlocksEventWrites()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), null);
        db.AdministrativeCorrespondenceEvents.Add(NewEvent());
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]