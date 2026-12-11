using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PersianDateFormatterTests
{
    [Fact]
    public void FormatsGregorianDateAsJalali()
        => Assert.Equal("1405/09/20", PersianDateFormatter.Format(new DateTime(2026, 12, 11)));

    [Fact]
    public void FormatsJalaliDateAndTimeWhenRequested()
        => Assert.Equal("1405/09/20 13:45", PersianDateFormatter.Format(new DateTime(2026, 12, 11, 13, 45, 0), includeTime: true));

    [Fact]
    public void TodayReturnsJalaliDateShape()
    {
        var value = PersianDateFormatter.Today;
        Assert.Equal(10, value.Length);
        Assert.StartsWith("14", value);
        Assert.Equal('/', value[4]);
        Assert.Equal('/', value[7]);
    }
}
