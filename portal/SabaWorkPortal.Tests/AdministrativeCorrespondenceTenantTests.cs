using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class AdministrativeCorrespondenceTenantTests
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

    private static AdministrativeCorrespondence NewLetter(string subject, int companyId = 0) => new()
    {
        CompanyId = companyId,
        RegistryNumber = Guid.NewGuid().ToString("N"),
        Direction = CorrespondenceDirection.Incoming,
        Subject = subject,
        Body = "متن آزمایشی نامه",
        SenderName = "فرستنده آزمایشی",
        RecipientName = "گیرنده آزمایشی",
        CreatedByUserId = "test-user"
    };

    [Fact]
    public async Task CorrespondenceQueries_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = CreateContext(database, 101))
        {
            companyA.AdministrativeCorrespondences.Add(NewLetter("نامه شرکت الف"));
            await companyA.SaveChangesAsync();
        }
        await using (var companyB = CreateContext(database, 202))
        {
            companyB.AdministrativeCorrespondences.Add(NewLetter("نامه شرکت ب"));
            await companyB.SaveChangesAsync();
        }

        await using var selected = CreateContext(database, 101);
        var rows = await selected.AdministrativeCorrespondences.AsNoTracking().ToListAsync();
        Assert.Single(rows);
        Assert.Equal("نامه شرکت الف", rows[0].Subject);
        Assert.Equal(101, rows[0].CompanyId);
    }

    [Fact]
    public async Task NewCorrespondence_CompanyIdIsStampedFromValidatedScope()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 303);
        var letter = NewLetter("نامه با شناسه جعلی", 999);
        db.AdministrativeCorrespondences.Add(letter);
        await db.SaveChangesAsync();
        Assert.Equal(303, letter.CompanyId);
    }

    [Fact]
    public void CrossCompanyCorrespondenceUpdate_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 404);
        var foreign = NewLetter("نامه متعلق به شرکت دیگر", 505);
        foreign.Id = 12;
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Subject).CurrentValue = "تغییر غیرمجاز";
        db.Entry(foreign).Property(x => x.Subject).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void CrossCompanyCorrespondenceDelete_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 606);
        var foreign = NewLetter("نامه متعلق به شرکت دیگر", 707);
        foreign.Id = 13;
        db.Attach(foreign);
        db.Remove(foreign);
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksCorrespondence()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 808))
        {
            tenant.AdministrativeCorrespondences.Add(NewLetter("نامه محرمانه"));
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.AdministrativeCorrespondences.AsNoTracking().ToListAsync());
        noTenant.AdministrativeCorrespondences.Add(NewLetter("نامه بدون شرکت"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => noTenant.SaveChangesAsync());
    }
    [Fact]
    public async Task CorrespondenceEvents_AreStampedToTheActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 909);
        var item = new AdministrativeCorrespondenceEvent
        {
            CompanyId = 1,
            CorrespondenceId = 55,
            ActorUserId = "test-user",
            EventType = "StatusChanged",
            Description = "تغییر وضعیت آزمایشی"
        };
        db.AdministrativeCorrespondenceEvents.Add(item);
        await db.SaveChangesAsync();
        Assert.Equal(909, item.CompanyId);
    }

    [Fact]
    public void CrossCompanyCorrespondenceEventUpdate_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 1001);
        var foreign = new AdministrativeCorrespondenceEvent
        {
            CompanyId = 2002,
            Id = 17,
            CorrespondenceId = 33,
            ActorUserId = "foreign-user",
            EventType = "StatusChanged",
            Description = "رویداد متعلق به شرکت دیگر"
        };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Description).CurrentValue = "تغییر غیرمجاز";
        db.Entry(foreign).Property(x => x.Description).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

}
