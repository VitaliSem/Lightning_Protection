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
            new CalculationMethodOption(CalculationMethod.RD_34_21_122, "RD 34.21.122", "RD 34.21.122-87", "RU", 1987,
                "Appendix 3 of RD 34.21.122-87: protection zones A and B of rod and wire lightning protectors.",
                new[]
                {
                    LightningProtectionReliability.P0_995,
                    LightningProtectionReliability.P0_950
                },
                selectsZone: true, hasWindowPage: false),
        };

        public CalculationMethod Method { get; }
        public string Code { get; }
        public string Name { get; }
        public string Country { get; }
        public int Year { get; }
        public string Description { get; }
        public IReadOnlyList<LightningProtectionReliability> Reliabilities { get; }
        public bool SelectsZone { get; }
        public bool HasWindowPage { get; }

        public CalculationMethodOption(CalculationMethod method, string code, string name, string country, int year,
            string description, IReadOnlyList<LightningProtectionReliability> reliabilities,
            bool selectsZone = false, bool hasWindowPage = true)
        {
            Method = method;
            Code = code;
            Name = name;
            Country = country;
            Year = year;
            Description = description;
            Reliabilities = reliabilities;
            SelectsZone = selectsZone;
            HasWindowPage = hasWindowPage;
        }

        public override string ToString() => Name;
    }
}
