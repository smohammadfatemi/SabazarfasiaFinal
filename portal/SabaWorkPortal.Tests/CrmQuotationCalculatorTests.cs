using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationCalculatorTests
{
    [Fact]
    public void Recalculate_UsesServerSideLineValuesAndAggregates()
    {
        var quotation = new CrmQuotation { CurrencyCode = "IRR" };
        quotation.Lines.Add(new CrmQuotationLine { LineNumber = 1, Quantity = 2, UnitPrice = 100, DiscountAmount = 10, TaxAmount = 5, FeesAmount = 3 });
        quotation.Lines.Add(new CrmQuotationLine { LineNumber = 2, Quantity = 3, UnitPrice = 50, DiscountAmount = 0, TaxAmount = 4, FeesAmount = 0 });
        var totals = CrmQuotationCalculator.Recalculate(quotation);
        Assert.Equal(350m, totals.Subtotal);
        Assert.Equal(10m, totals.DiscountTotal);
        Assert.Equal(9m, totals.TaxTotal);
        Assert.Equal(3m, totals.FeesTotal);
        Assert.Equal(352m, totals.GrandTotal);
        Assert.Equal(198m, quotation.Lines.Single(x => x.LineNumber == 1).LineTotal);
    }

    [Fact]
    public void Recalculate_RequiresExplicitCurrency()
    {
        var quotation = new CrmQuotation();
        quotation.Lines.Add(new CrmQuotationLine { LineNumber = 1, Quantity = 1, UnitPrice = 1 });
        Assert.Throws<ArgumentException>(() => CrmQuotationCalculator.Recalculate(quotation));
    }

    [Fact]
    public void Recalculate_RejectsDiscountAboveGrossLineAmount()
    {
        var quotation = new CrmQuotation { CurrencyCode = "EUR" };
        quotation.Lines.Add(new CrmQuotationLine { LineNumber = 1, Quantity = 1, UnitPrice = 10, DiscountAmount = 11 });
        Assert.Throws<ArgumentOutOfRangeException>(() => CrmQuotationCalculator.Recalculate(quotation));
    }

    [Fact]
    public void Recalculate_RequiresAtLeastOneLine()
    {
        var quotation = new CrmQuotation { CurrencyCode = "IRR" };
        Assert.Throws<ArgumentException>(() => CrmQuotationCalculator.Recalculate(quotation));
    }
}
