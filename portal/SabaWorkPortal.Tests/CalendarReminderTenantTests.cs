using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CalendarReminderTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public async Task ReminderLookup_IsLimitedToCurrentCompanyAndOwner()
    {
        var database = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options;
        await using (var seed = new PortalDbContext(options, new Scope(5)))
        {
            seed.Notes.AddRange(
                new PortalNote { CompanyId = 5, UserId = "owner-a", Title = "Own", Body = "Own", ReminderAtUtc = DateTime.UtcNow.AddHours(1) },
                new PortalNote { CompanyId = 5, UserId = "owner-b", Title = "Other user", Body = "Other user", ReminderAtUtc = DateTime.UtcNow.AddHours(1) });
            await seed.SaveChangesAsync();
        }
        await using (var otherCompany = new PortalDbContext(options, new Scope(6)))
        {
            otherCompany.Notes.Add(new PortalNote { CompanyId = 6, UserId = "owner-a", Title = "Other company", Body = "Other company", ReminderAtUtc = DateTime.UtcNow.AddHours(1) });
            await otherCompany.SaveChangesAsync();
        }
        await using var current = new PortalDbContext(options, new Scope(5));
        var note = await current.Notes.FirstOrDefaultAsync(x => x.UserId == "owner-a" && x.ReminderAtUtc != null);
        Assert.NotNull(note);
        Assert.Equal("Own", note.Title);
        Assert.Single(await current.Notes.Where(x => x.UserId == "owner-a").ToListAsync());
    }
}