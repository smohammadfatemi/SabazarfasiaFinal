using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PersianDateParserTests
{
    [Theory]
    [InlineData("1405/09/20")]
    [InlineData("۱۴۰۵/۰۹/۲۰")]
    [InlineData("١٤٠٥/٠٩/٢٠")]
    [InlineData("1405-09-20")]
    public void ParsesPersianDateAndNormalizesPersianAndArabicDigits(string value)
    {
        Assert.True(PersianDateParser.TryParseDate(value, out var date));
        Assert.Equal(new DateOnly(2026, 12, 11), date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1405/13/01")]
    [InlineData("1405/00/10")]
    [InlineData("1405/09/32")]
    [InlineData("2026/12/11")]
    [InlineData("1405/09")]
    [InlineData("abc")]
    public void RejectsInvalidOrNonPersianDateInput(string value)
        => Assert.False(PersianDateParser.TryParseDate(value, out _));
}
