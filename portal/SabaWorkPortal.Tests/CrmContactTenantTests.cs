using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmContactTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Db(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task ContactsAndContactGroups_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenantOne = Db(database, 1))
        {
            var customer = new CrmCustomer { Name = "Customer one", OwnerUserId = "owner-one" };
            tenantOne.CrmCustomers.Add(customer);
            await tenantOne.SaveChangesAsync();
            var contact = new CrmContact { CustomerId = customer.Id, FullName = "Contact one" };
            var group = new CrmContactGroup { Name = "Group one", CreatedByUserId = "owner-one" };
            tenantOne.CrmContacts.Add(contact);
            tenantOne.CrmContactGroups.Add(group);
            await tenantOne.SaveChangesAsync();
            tenantOne.CrmContactGroupMembers.Add(new CrmContactGroupMember
            {
                ContactGroupId = group.Id, ContactId = contact.Id, AddedByUserId = "owner-one"
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = Db(database, 2))
        {
            var customer = new CrmCustomer { Name = "Customer two", OwnerUserId = "owner-two" };
            tenantTwo.CrmCustomers.Add(customer);
            await tenantTwo.SaveChangesAsync();
            tenantTwo.CrmContacts.Add(new CrmContact { CustomerId = customer.Id, FullName = "Contact two" });
            tenantTwo.CrmContactGroups.Add(new CrmContactGroup { Name = "Group two", CreatedByUserId = "owner-two" });
            await tenantTwo.SaveChangesAsync();
        }

        await using var selected = Db(database, 1);
        Assert.Equal("Contact one", Assert.Single(await selected.CrmContacts.ToListAsync()).FullName);
        Assert.Equal("Group one", Assert.Single(await selected.CrmContactGroups.ToListAsync()).Name);
        Assert.Single(await selected.CrmContactGroupMembers.ToListAsync());
    }

    [Fact]
    public async Task NewContactAndGroupMember_AreStampedWithActiveCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 7);
        var customer = new CrmCustomer { Name = "Customer", OwnerUserId = "owner" };
        db.CrmCustomers.Add(customer);
        await db.SaveChangesAsync();
        var contact = new CrmContact { CompanyId = 999, CustomerId = customer.Id, FullName = "Primary contact" };
        var group = new CrmContactGroup { CompanyId = 999, Name = "Decision makers", CreatedByUserId = "owner" };
        db.CrmContacts.Add(contact);
        db.CrmContactGroups.Add(group);
        await db.SaveChangesAsync();
        var member = new CrmContactGroupMember
        {
            CompanyId = 999, ContactId = contact.Id, ContactGroupId = group.Id, AddedByUserId = "owner"
        };
        db.CrmContactGroupMembers.Add(member);
        await db.SaveChangesAsync();
        Assert.Equal(7, contact.CompanyId);
        Assert.Equal(7, group.CompanyId);
        Assert.Equal(7, member.CompanyId);
    }

    [Fact]
    public void ForeignCompanyContactUpdate_IsRejected()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CrmContact { Id = 12, CompanyId = 9, CustomerId = 2, FullName = "Foreign contact" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.FullName).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.FullName).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void MissingCompanyScope_BlocksContactWrites()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), null);
        db.CrmContacts.Add(new CrmContact { CustomerId = 1, FullName = "No tenant" });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Empty(db.CrmContacts.ToList());
    }
}
