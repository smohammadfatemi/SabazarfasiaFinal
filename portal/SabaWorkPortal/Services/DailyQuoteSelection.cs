namespace SabaWorkPortal.Services;

public static class DailyQuoteSelection
{
    public static int GetOffset(DateOnly tehranDate, int activeQuoteCount)
    {
        if (activeQuoteCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(activeQuoteCount), "At least one active quote is required.");

        return (int)(((long)tehranDate.DayNumber % activeQuoteCount + activeQuoteCount) % activeQuoteCount);
    }
}
