using System.Collections.Generic;
using LP.Core.Enums;

namespace LP.Core.Models.Calculation
{
    public class CalculationMethodOption
    {
        public static IReadOnlyList<CalculationMethodOption> All { get; } = new[]
        {
            new CalculationMethodOption(CalculationMethod.SN_4_04_03, "SN 4.04.03-2020",
                "Section 10.1 of SN 4.04.03-2020: protection zones of rod and wire lightning protectors up to 150 m.",
                new[]
                {
                    LightningProtectionReliability.P0_900,
                    LightningProtectionReliability.P0_990,
                    LightningProtectionReliability.P0_999
                }),
        };

        public CalculationMethod Method { get; }
        public string Name { get; }
        public string Description { get; }
        public IReadOnlyList<LightningProtectionReliability> Reliabilities { get; }

        public CalculationMethodOption(CalculationMethod method, string name, string description,
            IReadOnlyList<LightningProtectionReliability> reliabilities)
        {
            Method = method;
            Name = name;
            Description = description;
            Reliabilities = reliabilities;
        }

        public override string ToString() => Name;
    }
}
