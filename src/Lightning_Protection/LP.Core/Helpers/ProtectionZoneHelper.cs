using System;
using LP.Core.Enums;

namespace LP.Core.Helpers
{
    // RD 34.21.122-87: zone A has a reliability of 0.995 and higher, zone B of 0.95 and higher
    public static class ProtectionZoneHelper
    {
        public static LightningProtectionReliability ToReliability(ProtectionZoneType zone)
        {
            switch (zone)
            {
                case ProtectionZoneType.A: return LightningProtectionReliability.P0_995;
                case ProtectionZoneType.B: return LightningProtectionReliability.P0_950;
                default: throw new ArgumentOutOfRangeException(nameof(zone), "Unknown protection zone type.");
            }
        }

        public static ProtectionZoneType FromReliability(LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995: return ProtectionZoneType.A;
                case LightningProtectionReliability.P0_950: return ProtectionZoneType.B;
                default: return ProtectionZoneType.NotSpecified;
            }
        }
    }
}
