using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(databaseName).Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public void Recalculate_UsesServerSideDecimalTotalsAndCurrency()
    {
        var quotation = new CrmQuotation
        {
            CurrencyCode = "IRR",
            GrandTotal = 1m,
            Lines =
            [
                new CrmQuotationLine { LineNumber = 1, Quantity = 2.5m, UnitPrice = 100.25m, DiscountAmount = 10m, TaxAmount = 5m, FeesAmount = 2m },
                new CrmQuotationLine { LineNumber = 2, Quantity = 1m, UnitPrice = 3.335m }
            ]
        };

        CrmQuotationCalculator.Recalculate(quotation);

        Assert.Equal(253.97m, quotation.Subtotal);
        Assert.Equal(10m, quotation.DiscountTotal);
        Assert.Equal(5m, quotation.TaxTotal);
        Assert.Equal(2m, quotation.FeesTotal);
        Assert.Equal(250.97m, quotation.GrandTotal);
        Assert.Equal(247.63m, quotation.Lines.Single(x => x.LineNumber == 1).LineTotal);
        Assert.Equal(3.34m, quotation.Lines.Single(x => x.LineNumber == 2).LineTotal);
    }

    [Fact]
    public void Recalculate_RejectsMissingCurrencyAndEmptyLines()
    {
        var quotation = new CrmQuotation();
        Assert.Throws<InvalidOperationException>(() => CrmQuotationCalculator.Recalculate(quotation));
        quotation.CurrencyCode = "IRR";
        Assert.Throws<InvalidOperationException>(() => CrmQuotationCalculator.Recalculate(quotation));
    }

    [Fact]
    public void Recalculate_RejectsDiscountAboveGrossLineAmount()
    {
        var quotation = new CrmQuotation
        {
            CurrencyCode = "IRR",
            Lines = [new CrmQuotationLine { LineNumber = 1, Quantity = 1, UnitPrice = 10, DiscountAmount = 10.01m }]
        };

        Assert.Throws<InvalidOperationException>(() => CrmQuotationCalculator.Recalculate(quotation));
    }

    [Fact]
    public async Task QuotationQueryFilterAndWrites_AreCompanyScoped()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyOne = CreateContext(database, 1))
        {
            companyOne.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "QT-000001", CustomerId = 1, CurrencyCode = "IRR", OwnerUserId = "one", CreatedByUserId = "one" });
            await companyOne.SaveChangesAsync();
        }
        await using (var companyTwo = CreateContext(database, 2))
        {
            companyTwo.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "QT-000001", CustomerId = 1, CurrencyCode = "IRR", OwnerUserId = "two", CreatedByUserId = "two" });
            await companyTwo.SaveChangesAsync();
        }
        await using (var selected = CreateContext(database, 1))
        {
            var rows = await selected.CrmQuotations.AsNoTracking().ToListAsync();
            Assert.Single(rows);
            Assert.Equal(1, rows[0].CompanyId);
            Assert.Equal("one", rows[0].OwnerUserId);
        }
        await using var missingScope = CreateContext(database, null);
        Assert.Empty(await missingScope.CrmQuotations.AsNoTracking().ToListAsync());
        missingScope.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "QT-000002", CustomerId = 1, CurrencyCode = "IRR", OwnerUserId = "none", CreatedByUserId = "none" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
    }
}