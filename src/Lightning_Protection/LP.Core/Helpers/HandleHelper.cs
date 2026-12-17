using System.Globalization;

namespace LP.Core.Helpers
{
    public static class HandleHelper
    {
        public static bool TryParse(string handle, out long value)
        {
            value = 0;

            return !string.IsNullOrWhiteSpace(handle)
                && long.TryParse(handle, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value)
                && value > 0;
        }
    }
}
