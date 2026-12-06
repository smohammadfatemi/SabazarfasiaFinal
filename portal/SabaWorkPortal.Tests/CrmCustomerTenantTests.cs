using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmCustomerTenantTests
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

    [Fact]
    public async Task CustomerQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var first = CreateContext(database, 101))
        {
            first.CrmCustomers.Add(new CrmCustomer { Name = "Customer A", OwnerUserId = "owner-a" });
            await first.SaveChangesAsync();
        }

        await using (var second = CreateContext(database, 202))
        {
            second.CrmCustomers.Add(new CrmCustomer { Name = "Customer B", OwnerUserId = "owner-b" });
            await second.SaveChangesAsync();
        }

        await using var selected = CreateContext(database, 101);
        var customers = await selected.CrmCustomers.AsNoTracking().ToListAsync();

        Assert.Single(customers);
        Assert.Equal("Customer A", customers[0].Name);
        Assert.Equal(101, customers[0].CompanyId);
    }

    [Fact]
    public async Task CustomerAddedWithForgedCompanyId_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 303);
        var customer = new CrmCustomer
        {
            CompanyId = 999,
            Name = "Tenant-safe customer",
            OwnerUserId = "sales-user"
        };

        db.CrmCustomers.Add(customer);
        await db.SaveChangesAsync();

        Assert.Equal(303, customer.CompanyId);
    }

    [Fact]
    public void CustomerUpdateFromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 404);
        var foreign = new CrmCustomer
        {
            Id = 17,
            CompanyId = 505,
            Name = "Foreign customer",
            OwnerUserId = "foreign-owner"
        };

        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Name).CurrentValue = "Tampered customer";
        db.Entry(foreign).Property(x => x.Name).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksCustomerWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 606))
        {
            tenant.CrmCustomers.Add(new CrmCustomer
            {
                Name = "Visible only to tenant 606",
                OwnerUserId = "owner"
            });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.CrmCustomers.AsNoTracking().ToListAsync());

        noTenant.CrmCustomers.Add(new CrmCustomer
        {
            Name = "Must not be written",
            OwnerUserId = "owner"
        });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }

    [Fact]
    public void CustomerDeleteFromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 707);
        var foreign = new CrmCustomer
        {
            Id = 29,
            CompanyId = 808,
            Name = "Foreign customer",
            OwnerUserId = "foreign-owner"
        };

        db.Attach(foreign);
        db.Remove(foreign);

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }
}
