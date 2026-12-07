using System.ComponentModel;

namespace LP.Core.Enums
{
    public enum ProtectionAreaKind
    {
        [Description("Not specified")]
        NotSpecified = 0,

        [Description("Single rod")]
        SingleRod = 1,

        [Description("Single wire")]
        SingleWire = 2,

        [Description("Double rod")]
        DoubleRod = 3,

        [Description("Double wire")]
        DoubleWire = 4,

        [Description("Combined rods")]
        Combined = 5
    }
}
