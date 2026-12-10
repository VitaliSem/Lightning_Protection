using System;
using System.Collections.Generic;
using System.Linq;

namespace LP.Core.Models.Settings
{
    public class DrawingUnitOption
    {
        public const string MillimetersCode = "mm";
        public const string CentimetersCode = "cm";
        public const string MetersCode = "m";

        public static IReadOnlyList<DrawingUnitOption> All { get; } = new[]
        {
            new DrawingUnitOption(MillimetersCode, "Millimeters"),
            new DrawingUnitOption(CentimetersCode, "Centimeters"),
            new DrawingUnitOption(MetersCode, "Meters"),
        };

        public string Code { get; }
        public string Name { get; }

        public DrawingUnitOption(string code, string name)
        {
            Code = code;
            Name = name;
        }

        public static DrawingUnitOption Find(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            return All.FirstOrDefault(o => string.Equals(o.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public override string ToString() => Name;
    }
}
