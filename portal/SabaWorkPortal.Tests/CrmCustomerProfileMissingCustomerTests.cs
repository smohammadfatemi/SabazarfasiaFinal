using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Pages.CRM;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmCustomerProfileMissingCustomerTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PageContext Context() => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "crm-user")], "test"))
        }
    };

    [Fact]
    public async Task GetHandler_WithoutCustomerIdRedirectsToCustomerList()
    {
        await using var db = new PortalDbContext(
            new DbContextOptionsBuilder<PortalDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options,
            new Scope(4));

        var page = new CustomerProfileModel(db) { PageContext = Context() };
        var result = await page.OnGetAsync(0);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/CRM/Customers", redirect.PageName);
    }

    [Fact]
    public async Task GetHandler_UnknownCustomerReturnsNotFound()
    {
        await using var db = new PortalDbContext(
            new DbContextOptionsBuilder<PortalDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options,
            new Scope(4));

        var page = new CustomerProfileModel(db) { PageContext = Context() };
        var result = await page.OnGetAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }
}
