using SabaWorkPortal.Pages.UMIMOM;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomJalaliMarketDateTests
{
    [Fact]
    public void Accepts_A_Complete_Jalali_Month_That_Spans_Gregorian_Months()
    {
        Assert.True(MarketModel.TryParseJalali("1405/01/01", out var start));
        Assert.True(MarketModel.TryParseJalali("1405/01/31", out var end));
        Assert.Equal(new DateOnly(2026, 3, 21), start);
        Assert.Equal(new DateOnly(2026, 4, 20), end);
        Assert.True(MarketModel.IsWholeJalaliMonth(start, end));
    }

    [Fact]
    public void Rejects_A_Partial_Jalali_Month()
    {
        Assert.True(MarketModel.TryParseJalali("1405/01/02", out var start));
        Assert.True(MarketModel.TryParseJalali("1405/01/31", out var end));
        Assert.False(MarketModel.IsWholeJalaliMonth(start, end));
    }
}
