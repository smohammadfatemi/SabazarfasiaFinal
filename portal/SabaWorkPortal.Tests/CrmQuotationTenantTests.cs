using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string name, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task QuotationAndChildren_AreTenantScoped()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 1))
        {
            var quotation = new CrmQuotation { DocumentNumber = "Q-1", PriceRequestId = 1, CustomerId = 1, CurrencyCode = "IRR" };
            quotation.Lines.Add(new CrmQuotationLine { LineNumber = 1, ProductNameSnapshot = "Pan", Quantity = 2, UnitPrice = 100 });
            tenant.CrmQuotations.Add(quotation);
            await tenant.SaveChangesAsync();
            Assert.Equal(1, quotation.CompanyId);
            Assert.All(quotation.Lines, line => Assert.Equal(1, line.CompanyId));
        }
        await using (var tenant = CreateContext(database, 2))
        {
            tenant.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "Q-2", PriceRequestId = 2, CustomerId = 2, CurrencyCode = "IRR" });
            await tenant.SaveChangesAsync();
        }
        await using var selected = CreateContext(database, 1);
        Assert.Single(await selected.CrmQuotations.AsNoTracking().ToListAsync());
        Assert.Single(await selected.CrmQuotationLines.AsNoTracking().ToListAsync());
        Assert.Equal("Q-1", (await selected.CrmQuotations.SingleAsync()).DocumentNumber);
    }

    [Fact]
    public void QuotationUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new CrmQuotation { Id = 12, CompanyId = 9, DocumentNumber = "Q-foreign", PriceRequestId = 1, CustomerId = 1, CurrencyCode = "IRR" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.DocumentNumber).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.DocumentNumber).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksQuotationWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            tenant.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "Q-3", PriceRequestId = 3, CustomerId = 3, CurrencyCode = "IRR" });
            await tenant.SaveChangesAsync();
        }
        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.CrmQuotations.AsNoTracking().ToListAsync());
        noTenant.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "Q-none", PriceRequestId = 4, CustomerId = 4, CurrencyCode = "IRR" });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}
