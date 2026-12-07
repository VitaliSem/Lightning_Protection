using System;
using System.ComponentModel;
using System.Reflection;

namespace LP.Core.Helpers
{
    public static class EnumHelper
    {
        /// <summary>Returns the display text of an enum value: its description attribute, or its name when it has none.</summary>
        public static string GetDescription(Enum value)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            var name = value.ToString();
            var field = value.GetType().GetField(name);
            var attribute = field?.GetCustomAttribute<DescriptionAttribute>(false);

            return attribute?.Description ?? name;
        }
    }
}
