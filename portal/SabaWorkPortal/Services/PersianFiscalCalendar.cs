using System.Globalization;

namespace SabaWorkPortal.Services;

public static class PersianFiscalCalendar
{
    private static readonly PersianCalendar Calendar = new();
    private static readonly TimeZoneInfo Tehran = ResolveTehran();

    public static DateTime TehranNow(DateTime utcNow)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), Tehran);

    public static DateOnly Today(DateTime utcNow)
        => DateOnly.FromDateTime(TehranNow(utcNow));

    public static (DateOnly Start, DateOnly End, int PersianYear) CurrentYear(DateTime utcNow)
    {
        var local = TehranNow(utcNow);
        var year = Calendar.GetYear(local);
        var start = Calendar.ToDateTime(year, 1, 1, 0, 0, 0, 0);
        var end = Calendar.ToDateTime(year, 12, Calendar.GetDaysInMonth(year, 12), 0, 0, 0, 0);
        return (DateOnly.FromDateTime(start), DateOnly.FromDateTime(end), year);
    }

    private static TimeZoneInfo ResolveTehran()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"); }
        catch (InvalidTimeZoneException) { return TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"); }
    }
}