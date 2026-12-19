using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class DailyQuoteSelectionTests
{
    [Fact]
    public void SameTehranDateAlwaysSelectsSameQuote()
    {
        var date = new DateOnly(2026, 12, 19);
        Assert.Equal(DailyQuoteSelection.GetOffset(date, 9464), DailyQuoteSelection.GetOffset(date, 9464));
    }

    [Fact]
    public void ConsecutiveDatesAdvanceWithoutImmediateRepetition()
    {
        var first = DailyQuoteSelection.GetOffset(new DateOnly(2026, 12, 19), 9464);
        var second = DailyQuoteSelection.GetOffset(new DateOnly(2026, 12, 20), 9464);
        Assert.Equal((first + 1) % 9464, second);
    }

    [Fact]
    public void SelectionWrapsAfterTheEntireLibraryHasBeenShown()
    {
        var first = DailyQuoteSelection.GetOffset(new DateOnly(2026, 12, 19), 9464);
        var afterCycle = DailyQuoteSelection.GetOffset(new DateOnly(2026, 12, 19).AddDays(9464), 9464);
        Assert.Equal(first, afterCycle);
    }

    [Fact]
    public void EmptyLibraryIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DailyQuoteSelection.GetOffset(new DateOnly(2026, 12, 19), 0));
    }
}
