using System.Globalization;
using System.Text;

namespace SabaWorkPortal.Services;

public static class PersianDateParser
{
    private static readonly PersianCalendar Calendar = new();

    public static bool TryParseDate(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var normalized = NormalizeDigits(value.Trim())
            .Replace('-', '/')
            .Replace('.', '/');
        var parts = normalized.Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            return false;

        if (year is < 1200 or > 1600) return false;

        try
        {
            var gregorian = Calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
            date = DateOnly.FromDateTime(gregorian);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static string NormalizeDigits(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is >= '۰' and <= '۹')
                builder.Append((char)('0' + character - '۰'));
            else if (character is >= '٠' and <= '٩')
                builder.Append((char)('0' + character - '٠'));
            else
                builder.Append(character);
        }
        return builder.ToString();
    }
}
