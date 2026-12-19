using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SupplierPayablesAgingCalculatorTests
{
    [Fact]
    public void Calculate_ClassifiesDueDateBoundariesAndSeparatesCurrencies()
    {
        var asOf = new DateTime(2026, 12, 12);
        var rows = SupplierPayablesAgingCalculator.Calculate(
        [
            new("IRR", asOf, 10m),
            new("IRR", asOf.AddDays(-1), 20m),
            new("IRR", asOf.AddDays(-30), 30m),
            new("IRR", asOf.AddDays(-31), 40m),
            new("IRR", asOf.AddDays(-60), 50m),
            new("IRR", asOf.AddDays(-61), 60m),
            new("IRR", asOf.AddDays(-90), 70m),
            new("IRR", asOf.AddDays(-91), 80m),
            new("IRR", null, 90m),
            new("USD", asOf.AddDays(-10), 7m)
        ], asOf);

        var irr = Assert.Single(rows, x => x.CurrencyCode == "IRR");
        Assert.Equal(10m, irr.NotDue);
        Assert.Equal(50m, irr.Days1To30);
        Assert.Equal(90m, irr.Days31To60);
        Assert.Equal(130m, irr.Days61To90);
        Assert.Equal(80m, irr.Over90Days);
        Assert.Equal(90m, irr.NoDueDate);
        Assert.Equal(450m, irr.Total);

        var usd = Assert.Single(rows, x => x.CurrencyCode == "USD");
        Assert.Equal(7m, usd.Days1To30);
        Assert.Equal(7m, usd.Total);
    }

    [Fact]
    public void Calculate_ExcludesZeroAndNegativeBalances()
    {
        var rows = SupplierPayablesAgingCalculator.Calculate(
        [
            new("IRR", DateTime.UtcNow.Date.AddDays(-5), 0m),
            new("IRR", DateTime.UtcNow.Date.AddDays(-5), -1m)
        ], DateTime.UtcNow.Date);

        Assert.Empty(rows);
    }
}
