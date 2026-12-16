using System.Collections.Generic;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Combined;
using LP.Core.Models.LightningProtectors.SingleRod;

namespace LP.Core.Services.SN_4_04_03
{
    public static class CombinedProtectionService
    {
        /// <summary>
        /// Builds the double rod protection area of every pair of the rods that work together; pairs farther apart than
        /// Lmax or without an area at hx are skipped. Fails when no pair gives an area.
        /// </summary>
        public static OperationResult<CombinedProtectionAreas> GetCombinedProtectionAreas(
            IReadOnlyList<SingleRodLightningProtector> rods,
            LightningProtectionReliability reliability,
            double hx) =>
            ProtectionAreaService.GetCombinedProtectionAreas(rods, pair => DoubleRodProtectionService.Calculate(pair, reliability, hx), hx);
    }
}
