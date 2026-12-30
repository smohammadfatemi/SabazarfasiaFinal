using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmCustomerProfileTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Db(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task CustomerProfiles_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenantOne = Db(database, 1))
        {
            var customer = new CrmCustomer { Name = "Customer one", OwnerUserId = "owner-one" };
            tenantOne.CrmCustomers.Add(customer);
            await tenantOne.SaveChangesAsync();
            tenantOne.CrmCustomerProfiles.Add(new CrmCustomerProfile
            {
                CustomerId = customer.Id,
                EconomicCode = "EC-ONE",
                City = "City one"
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = Db(database, 2))
        {
            Assert.Empty(await tenantTwo.CrmCustomerProfiles.ToListAsync());
        }

        await using var selected = Db(database, 1);
        var profile = Assert.Single(await selected.CrmCustomerProfiles.ToListAsync());
        Assert.Equal("EC-ONE", profile.EconomicCode);
        Assert.Equal("City one", profile.City);
    }

    [Fact]
    public async Task NewCustomerProfile_IsStampedWithActiveCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 7);
        var customer = new CrmCustomer { Name = "Customer", OwnerUserId = "owner" };
        db.CrmCustomers.Add(customer);
        await db.SaveChangesAsync();

        var profile = new CrmCustomerProfile { CompanyId = 999, CustomerId = customer.Id, Mobile = "09120000000" };
        db.CrmCustomerProfiles.Add(profile);
        await db.SaveChangesAsync();

        Assert.Equal(7, profile.CompanyId);
    }

    [Fact]
    public void ForeignCompanyProfileUpdate_IsRejected()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CrmCustomerProfile { CompanyId = 9, CustomerId = 12, EconomicCode = "OLD" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.EconomicCode).CurrentValue = "CHANGED";
        db.Entry(foreign).Property(x => x.EconomicCode).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void MissingCompanyScope_BlocksCustomerProfileWrites()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), null);
        db.CrmCustomerProfiles.Add(new CrmCustomerProfile { CustomerId = 1, EconomicCode = "EC" });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Empty(db.CrmCustomerProfiles.ToList());
    }
}
