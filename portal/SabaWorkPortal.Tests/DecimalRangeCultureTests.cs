using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class DecimalRangeCultureTests
{
    [Fact]
    public void DecimalRangeBoundsAreParsedInvariantlyUnderPersianCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            var persianCulture = CultureInfo.GetCultureInfo("fa-IR");
            CultureInfo.CurrentCulture = persianCulture;
            CultureInfo.CurrentUICulture = persianCulture;

            var range = new RangeAttribute(typeof(decimal), "0.0001", "999999999")
            {
                ParseLimitsInInvariantCulture = true
            };

            Assert.True(range.IsValid(0.0001m));
            Assert.False(range.IsValid(0.00005m));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
