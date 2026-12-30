using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.CRM;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmCustomerProfilePageTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Db(string name, int? companyId) =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    private static PageContext Context() => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "crm-user")], "test"))
        }
    };

    [Fact]
    public async Task SaveHandler_CreatesCustomerProfileForActiveCompanyCustomer()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 4);
        var customer = new CrmCustomer { Name = "CRM customer", OwnerUserId = "crm-user" };
        db.CrmCustomers.Add(customer);
        await db.SaveChangesAsync();

        var page = new CustomerProfileModel(db) { PageContext = Context() };
        page.Profile = new CrmCustomerProfile
        {
            Mobile = "09120000000",
            EconomicCode = "EC-123",
            City = "Tehran",
            FinanceEmail = "finance@example.com"
        };

        var result = await page.OnPostSaveAsync(customer.Id);

        Assert.IsType<RedirectToPageResult>(result);
        var profile = Assert.Single(await db.CrmCustomerProfiles.ToListAsync());
        Assert.Equal(4, profile.CompanyId);
        Assert.Equal(customer.Id, profile.CustomerId);
        Assert.Equal("EC-123", profile.EconomicCode);
    }

    [Fact]
    public async Task SaveHandler_RejectsInvalidRoleEmailWithoutPersisting()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), 4);
        var customer = new CrmCustomer { Name = "CRM customer", OwnerUserId = "crm-user" };
        db.CrmCustomers.Add(customer);
        await db.SaveChangesAsync();

        var page = new CustomerProfileModel(db) { PageContext = Context() };
        page.Profile = new CrmCustomerProfile { FinanceEmail = "not-an-email" };

        var result = await page.OnPostSaveAsync(customer.Id);

        Assert.IsType<PageResult>(result);
        Assert.Empty(await db.CrmCustomerProfiles.ToListAsync());
    }
}
