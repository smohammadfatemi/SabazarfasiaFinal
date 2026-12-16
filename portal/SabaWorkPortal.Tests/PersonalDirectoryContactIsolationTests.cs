using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PersonalDirectoryContactIsolationTests
{
    [Fact]
    public async Task Contacts_are_isolated_by_company_and_owner_even_without_owner_filter_in_query()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase($"directory-{Guid.NewGuid():N}")
            .Options;

        await using (var seed = new PortalDbContext(options, new TestCompanyScope(7), Accessor("user-a")))
        {
            seed.PersonalDirectoryContacts.AddRange(
                new PersonalDirectoryContact { CompanyId = 7, OwnerUserId = "user-a", FullName = "A Contact" },
                new PersonalDirectoryContact { CompanyId = 7, OwnerUserId = "user-b", FullName = "B Contact" },
                new PersonalDirectoryContact { CompanyId = 8, OwnerUserId = "user-a", FullName = "Other Company Contact" });
            await seed.SaveChangesAsync();
        }

        await using var readerA = new PortalDbContext(options, new TestCompanyScope(7), Accessor("user-a"));
        var userA = await readerA.PersonalDirectoryContacts.Select(x => x.FullName).ToListAsync();
        await using var readerB = new PortalDbContext(options, new TestCompanyScope(7), Accessor("user-b"));
        var userB = await readerB.PersonalDirectoryContacts.Select(x => x.FullName).ToListAsync();

        Assert.Equal(new[] { "A Contact" }, userA);
        Assert.Equal(new[] { "B Contact" }, userB);
    }

    private static IHttpContextAccessor Accessor(string userId) => new HttpContextAccessor
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "test"))
        }
    };

    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }
}