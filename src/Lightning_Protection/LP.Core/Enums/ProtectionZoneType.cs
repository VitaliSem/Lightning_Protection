using System.ComponentModel;

namespace LP.Core.Enums
{
    public enum ProtectionZoneType
    {
        [Description("Not specified")]
        NotSpecified = 0,

        [Description("Zone A")]
        A = 1,

        [Description("Zone B")]
        B = 2
    }
}
