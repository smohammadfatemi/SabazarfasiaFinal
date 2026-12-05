using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class NotesTenantTests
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
    public async Task NotesQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var first = CreateContext(database, 1))
        {
            first.Notes.Add(new PortalNote { UserId = "user-1", Title = "Private note A" });
            await first.SaveChangesAsync();
        }
        await using (var second = CreateContext(database, 2))
        {
            second.Notes.Add(new PortalNote { UserId = "user-2", Title = "Private note B" });
            await second.SaveChangesAsync();
        }
        await using var selected = CreateContext(database, 1);
        var notes = await selected.Notes.AsNoTracking().ToListAsync();
        Assert.Single(notes);
        Assert.Equal("Private note A", notes[0].Title);
        Assert.Equal(1, notes[0].CompanyId);
    }

    [Fact]
    public async Task NoteWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var note = new PortalNote { CompanyId = 999, UserId = "user-7", Title = "Reminder" };
        db.Notes.Add(note);
        await db.SaveChangesAsync();
        Assert.Equal(7, note.CompanyId);
    }

    [Fact]
    public void NoteUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new PortalNote { Id = 12, CompanyId = 9, UserId = "foreign", Title = "Foreign note" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Title).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.Title).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksNoteWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            tenant.Notes.Add(new PortalNote { UserId = "owner", Title = "Tenant note" });
            await tenant.SaveChangesAsync();
        }
        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.Notes.AsNoTracking().ToListAsync());
        noTenant.Notes.Add(new PortalNote { UserId = "owner", Title = "No tenant" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => noTenant.SaveChangesAsync());
    }
}
