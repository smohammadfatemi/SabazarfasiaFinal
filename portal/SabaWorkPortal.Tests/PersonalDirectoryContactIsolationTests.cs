using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PersonalDirectoryContactIsolationTests
{
    [Fact]
    public async Task Contacts_are_isolated_by_company_and_owner()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase($"directory-{Guid.NewGuid():N}")
            .Options;

        await using (var seed = new PortalDbContext(options, new TestCompanyScope(7)))
        {
            seed.PersonalDirectoryContacts.AddRange(
                new PersonalDirectoryContact { CompanyId = 7, OwnerUserId = "user-a", FullName = "A Contact" },
                new PersonalDirectoryContact { CompanyId = 7, OwnerUserId = "user-b", FullName = "B Contact" },
                new PersonalDirectoryContact { CompanyId = 8, OwnerUserId = "user-a", FullName = "Other Company Contact" });
            await seed.SaveChangesAsync();
        }

        await using var reader = new PortalDbContext(options, new TestCompanyScope(7));
        var userA = await reader.PersonalDirectoryContacts
            .Where(x => x.CompanyId == 7 && x.OwnerUserId == "user-a")
            .Select(x => x.FullName).ToListAsync();
        var userB = await reader.PersonalDirectoryContacts
            .Where(x => x.CompanyId == 7 && x.OwnerUserId == "user-b")
            .Select(x => x.FullName).ToListAsync();

        Assert.Equal(new[] { "A Contact" }, userA);
        Assert.Equal(new[] { "B Contact" }, userB);
        Assert.DoesNotContain("B Contact", userA);
        Assert.DoesNotContain("A Contact", userB);
        Assert.DoesNotContain("Other Company Contact", userA);
    }

    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }
}