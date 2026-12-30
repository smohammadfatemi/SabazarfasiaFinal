using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmContactCustomerLinkTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Db(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task ContactCanExistWithoutCustomer()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 3);
        var contact = new CrmContact { FullName = "Independent contact" };
        db.CrmContacts.Add(contact);
        await db.SaveChangesAsync();

        var saved = await db.CrmContacts.SingleAsync();
        Assert.Null(saved.CustomerId);
        Assert.Equal("Independent contact", saved.FullName);
    }

    [Fact]
    public async Task ContactCustomerLinks_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenantOne = Db(database, 1))
        {
            var customer = new CrmCustomer { Name = "Customer one", OwnerUserId = "owner-one" };
            var contact = new CrmContact { FullName = "Contact one" };
            tenantOne.CrmCustomers.Add(customer);
            tenantOne.CrmContacts.Add(contact);
            await tenantOne.SaveChangesAsync();
            tenantOne.CrmContactCustomerLinks.Add(new CrmContactCustomerLink
            {
                ContactId = contact.Id,
                CustomerId = customer.Id,
                IsPrimary = true,
                CreatedByUserId = "owner-one"
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = Db(database, 2))
        {
            Assert.Empty(await tenantTwo.CrmContactCustomerLinks.ToListAsync());
            var customer = new CrmCustomer { Name = "Customer two", OwnerUserId = "owner-two" };
            var contact = new CrmContact { FullName = "Contact two" };
            tenantTwo.CrmCustomers.Add(customer);
            tenantTwo.CrmContacts.Add(contact);
            await tenantTwo.SaveChangesAsync();
            tenantTwo.CrmContactCustomerLinks.Add(new CrmContactCustomerLink
            {
                ContactId = contact.Id,
                CustomerId = customer.Id,
                CreatedByUserId = "owner-two"
            });
            await tenantTwo.SaveChangesAsync();
            Assert.Single(await tenantTwo.CrmContactCustomerLinks.ToListAsync());
        }

        await using var selected = Db(database, 1);
        Assert.Single(await selected.CrmContactCustomerLinks.ToListAsync());
        Assert.Equal("Contact one", (await selected.CrmContacts.SingleAsync()).FullName);
    }

    [Fact]
    public async Task NewCustomerLink_IsStampedWithActiveCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 7);
        var customer = new CrmCustomer { Name = "Customer", OwnerUserId = "owner" };
        var contact = new CrmContact { FullName = "Contact" };
        db.CrmCustomers.Add(customer);
        db.CrmContacts.Add(contact);
        await db.SaveChangesAsync();

        var link = new CrmContactCustomerLink
        {
            CompanyId = 999,
            ContactId = contact.Id,
            CustomerId = customer.Id,
            CreatedByUserId = "owner"
        };
        db.CrmContactCustomerLinks.Add(link);
        await db.SaveChangesAsync();

        Assert.Equal(7, link.CompanyId);
        Assert.Single(await db.CrmContactCustomerLinks.ToListAsync());
    }
}
