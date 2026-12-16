using System;
using LP.Core.Enums;

namespace LP.Core.Helpers
{
    public static class ReliabilityHelper
    {
        public static double ToValue(LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_900: return 0.900;
                case LightningProtectionReliability.P0_950: return 0.950;
                case LightningProtectionReliability.P0_990: return 0.990;
                case LightningProtectionReliability.P0_995: return 0.995;
                case LightningProtectionReliability.P0_999: return 0.999;
                default: throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }
    }
}
