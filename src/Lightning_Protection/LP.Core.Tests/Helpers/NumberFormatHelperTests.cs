using System.Globalization;
using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class NumberFormatHelperTests
{
    [Theory]
    [InlineData(1250.4, 0, "1250")]
    [InlineData(1250.4, 2, "1250.40")]
    [InlineData(1250.4, 6, "1250.400000")]
    [InlineData(-20.456, 2, "-20.46")]
    [InlineData(0, 2, "0.00")]
    public void FormatFixed_ReturnsTheDecimals(double value, int decimals, string expected)
    {
        Assert.Equal(expected, NumberFormatHelper.FormatFixed(value, decimals));
    }

    [Fact]
    public void FormatFixed_IgnoresCurrentCulture()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");

            Assert.Equal("12.50", NumberFormatHelper.FormatFixed(12.5, 2));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
