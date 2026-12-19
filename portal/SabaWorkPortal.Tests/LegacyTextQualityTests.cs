using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class LegacyTextQualityTests
{
    [Theory]
    [InlineData("\u0639\u0644\u06CC \u067E\u06CC\u0631\u0647\u0627\u062F\u06CC")]
    [InlineData("\u062D\u0633\u06CC\u0646 \u0633\u0648\u0627\u062F\u06AF\u0631")]
    [InlineData("\u062A\u0648\u06A9\u0644\u06CC")]
    [InlineData("\u0634\u0631\u06A9\u062A \u0635\u0628\u0627 \u0638\u0631\u0641 \u0622\u0633\u06CC\u0627")]
    [InlineData("Saba Zarf Asia")]
    [InlineData("VIPChef A1")]
    public void Valid_persian_and_latin_names_are_preserved(string value)
    {
        Assert.False(LegacyTextQuality.IsUnreadable(value));
    }

    [Theory]
    [InlineData("name ?unknown")]
    [InlineData("????")]
    [InlineData("\u00D9\u2026\u00D8\u00AD\u00D9\u2026\u00D8\u00AF")]
    [InlineData("\u00B1\u201E\u00B9\u0192\u2030\u2020\u2021\u201A\u2026")]
    [InlineData("name\uFFFD")]
    [InlineData("name\u0081")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Damaged_or_missing_text_is_rejected(string? value)
    {
        Assert.True(LegacyTextQuality.IsUnreadable(value));
    }
}
