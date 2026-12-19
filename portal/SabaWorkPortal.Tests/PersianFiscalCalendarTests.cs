using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PersianFiscalCalendarTests
{
    [Fact]
    public void FiscalYearStartsOnFirstFarvardinInTehran()
    {
        var result = PersianFiscalCalendar.CurrentYear(new DateTime(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1405, result.PersianYear);
        Assert.Equal(new DateOnly(2026, 3, 21), result.Start);
        Assert.Equal(new DateOnly(2027, 3, 20), result.End);
    }

    [Fact]
    public void TodayUsesTehranDateAcrossUtcMidnightBoundary()
    {
        var justBeforeTehranMidnight = new DateTime(2026, 12, 12, 20, 20, 0, DateTimeKind.Utc);
        var justAfterTehranMidnight = new DateTime(2026, 12, 12, 20, 31, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 12, 12), PersianFiscalCalendar.Today(justBeforeTehranMidnight));
        Assert.Equal(new DateOnly(2026, 12, 13), PersianFiscalCalendar.Today(justAfterTehranMidnight));
    }
}