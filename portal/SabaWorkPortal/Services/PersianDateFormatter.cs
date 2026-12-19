using System.Globalization;

namespace SabaWorkPortal.Services;

public static class PersianDateFormatter
{
    private static readonly PersianCalendar Calendar = new();

    public static string Today => Format(DateTime.Today);

    public static string Format(DateTime value, bool includeTime = false)
    {
        var date = $"{Calendar.GetYear(value):0000}/{Calendar.GetMonth(value):00}/{Calendar.GetDayOfMonth(value):00}";
        return includeTime ? $"{date} {value.ToString("HH:mm", CultureInfo.InvariantCulture)}" : date;
    }

    public static string FormatLocal(DateTime utcValue, bool includeTime = false)
        => Format(utcValue.ToLocalTime(), includeTime);
}
