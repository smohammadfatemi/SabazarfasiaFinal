using System.Text.RegularExpressions;

namespace SabaWorkPortal.Services;

/// <summary>
/// Removes isolated legacy encoding-artifact tokens from Tadbir names while
/// preserving readable Persian/Latin words. This is presentation-only; source data is untouched.
/// </summary>
public static class LegacyTextQuality
{
    private const string ArtifactCharacters =
        "\u00B1\u201E\u00B9\u0192\u2030\u2020\u2021\u201A\u2026\u256A\u02C6";

    private static readonly Regex ArtifactToken = new(
        @"(?<!\S)\S*[" + ArtifactCharacters + @"]\S*(?!\S)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex Whitespace = new(
        @"\s+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = ArtifactToken.Replace(value, " ");
        normalized = Whitespace.Replace(normalized, " ").Trim();

        var open = normalized.Count(character => character == '(');
        var close = normalized.Count(character => character == ')');
        while (open > close)
        {
            var index = normalized.LastIndexOf('(');
            if (index < 0) break;
            normalized = normalized.Remove(index, 1);
            open--;
        }
        while (close > open)
        {
            var index = normalized.IndexOf(')');
            if (index < 0) break;
            normalized = normalized.Remove(index, 1);
            close--;
        }

        normalized = Whitespace.Replace(normalized, " ").Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    public static bool IsUnreadable(string? value)
    {
        var normalized = Normalize(value);
        if (string.IsNullOrWhiteSpace(normalized))
            return true;

        return normalized.Contains('?')
            || normalized.Contains('\uFFFD')
            || normalized.Any(char.IsControl);
    }

    public static string NormalizeOrFallback(string? value, string? identity)
    {
        var normalized = Normalize(value);
        return IsUnreadable(normalized)
            ? BuildFallback(identity)
            : normalized!;
    }

    public static string BuildFallback(string? identity) =>
        "\u0646\u0627\u0645 \u0645\u0631\u062C\u0639 \u0646\u06CC\u0627\u0632\u0645\u0646\u062F \u0627\u0635\u0644\u0627\u062D" +
        (string.IsNullOrWhiteSpace(identity) ? string.Empty : " · " + identity);
}
