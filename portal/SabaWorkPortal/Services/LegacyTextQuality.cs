namespace SabaWorkPortal.Services;

/// <summary>
/// Detects actual text-decoding damage without rejecting valid Latin or Persian names.
/// </summary>
public static class LegacyTextQuality
{
    private static readonly string[] MojibakeMarkers =
    [
        "\u00C3", "\u00C2", "\u00E2\u20AC", "\u00EF\u00BF\u00BD",
        "\u00B1\u201E", "\u00B9\u0192", "\u2030\u2020", "\u2021\u201A",
        "\u201A\u2026"
    ];

    public static bool IsUnreadable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (value.Contains('?') || value.Contains('\uFFFD') || value.Any(char.IsControl))
            return true;

        if (MojibakeMarkers.Any(marker => value.Contains(marker, StringComparison.Ordinal)))
            return true;

        return System.Text.RegularExpressions.Regex.IsMatch(value, "[\\u00D8\\u00D9][\\u0080-\\u00BF]");
    }
}
