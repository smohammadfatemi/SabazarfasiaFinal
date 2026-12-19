using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyUserGroupTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new TestCompanyScope(companyId));

    [Fact]
    public async Task GroupsAndMembers_AreIsolatedAndStampedByCompany()
    {
        var name = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(name, companyId);
            var group = new CompanyUserGroup
            {
                CompanyId = 999, Code = $"TEAM-{companyId}", Name = $"Team {companyId}",
                GroupType = "Team", CreatedByUserId = $"admin-{companyId}"
            };
            db.CompanyUserGroups.Add(group);
            db.CompanyUserGroupMembers.Add(new CompanyUserGroupMember
            {
                CompanyId = 999, Group = group, UserId = $"member-{companyId}",
                AssignedByUserId = $"admin-{companyId}"
            });
            await db.SaveChangesAsync();
            Assert.Equal(companyId, group.CompanyId);
            Assert.Equal(companyId, Assert.Single(await db.CompanyUserGroupMembers.ToListAsync()).CompanyId);
        }

        await using var selected = CreateContext(name, 1);
        Assert.Equal("TEAM-1", Assert.Single(await selected.CompanyUserGroups.AsNoTracking().ToListAsync()).Code);
        Assert.Equal("member-1", Assert.Single(await selected.CompanyUserGroupMembers.AsNoTracking().ToListAsync()).UserId);
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksGroupWrites()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(name, 3))
        {
            tenant.CompanyUserGroups.Add(new CompanyUserGroup { Code = "TEAM-3", Name = "Team 3", GroupType = "Team", CreatedByUserId = "admin" });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(name, null);
        Assert.Empty(await noTenant.CompanyUserGroups.AsNoTracking().ToListAsync());
        noTenant.CompanyUserGroups.Add(new CompanyUserGroup { Code = "NO-TENANT", Name = "No tenant", GroupType = "Team", CreatedByUserId = "user" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => noTenant.SaveChangesAsync());
    }

    [Fact]
    public void CrossCompanyGroupUpdate_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CompanyUserGroup { Id = 12, CompanyId = 9, Code = "FOREIGN", Name = "Foreign", GroupType = "Team", CreatedByUserId = "foreign" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Name).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.Name).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }
}
