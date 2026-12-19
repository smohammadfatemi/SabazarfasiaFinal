using SabaWorkPortal.Pages.UMIMOM;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomMarketInputTests
{
    [Theory]
    [InlineData("1405/01/01")]
    [InlineData("۱۴۰۵/۰۱/۰۱")]
    [InlineData("١٤٠٥/٠١/٠١")]
    public void JalaliDateParser_AcceptsPersianAndLatinDigits(string value)
    {
        Assert.True(MarketModel.TryParseJalali(value, out var date));
        Assert.Equal("1405/01/01", MarketModel.FormatJalali(date));
    }

    [Theory]
    [InlineData("1405/13/01")]
    [InlineData("1405/00/10")]
    [InlineData("1405/01/32")]
    [InlineData("1405-01")]
    [InlineData("")]
    public void JalaliDateParser_RejectsInvalidDates(string value)
    {
        Assert.False(MarketModel.TryParseJalali(value, out _));
    }
}
