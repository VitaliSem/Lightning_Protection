using System.Globalization;

namespace LP.Core.Helpers
{
    public static class NumberFormatHelper
    {
        public static string FormatFixed(double value, int decimals) =>
            value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }
}
