using System.Collections.Generic;
using LP.Core.Enums;

namespace LP.Core.Models.Calculation
{
    public class CalculationMethodOption
    {
        public static IReadOnlyList<CalculationMethodOption> All { get; } = new[]
        {
            new CalculationMethodOption(CalculationMethod.SN_4_04_03, "SN 4.04.03", "SN 4.04.03-2020", "BY", 2020,
                "Section 10.1 of SN 4.04.03-2020: protection zones of rod and wire lightning protectors up to 150 m.",
                new[]
                {
                    LightningProtectionReliability.P0_900,
                    LightningProtectionReliability.P0_990,
                    LightningProtectionReliability.P0_999
                }),
            new CalculationMethodOption(CalculationMethod.SO_153_34_21_122, "SO 153-34.21.122", "SO 153-34.21.122-2003", "RU", 2003,
                "Section 3.3.2 of SO 153-34.21.122-2003: standard protection zones of rod and wire lightning protectors up to 150 m.",
                new[]
                {
                    LightningProtectionReliability.P0_900,
                    LightningProtectionReliability.P0_990,
                    LightningProtectionReliability.P0_999
                }),
        };

        public CalculationMethod Method { get; }
        public string Code { get; }
        public string Name { get; }
        public string Country { get; }
        public int Year { get; }
        public string Description { get; }
        public IReadOnlyList<LightningProtectionReliability> Reliabilities { get; }

        public CalculationMethodOption(CalculationMethod method, string code, string name, string country, int year,
            string description, IReadOnlyList<LightningProtectionReliability> reliabilities)
        {
            Method = method;
            Code = code;
            Name = name;
            Country = country;
            Year = year;
            Description = description;
            Reliabilities = reliabilities;
        }

        public override string ToString() => Name;
    }
}
