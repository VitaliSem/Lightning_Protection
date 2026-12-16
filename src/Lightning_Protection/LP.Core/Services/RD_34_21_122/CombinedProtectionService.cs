using System.Collections.Generic;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Combined;
using LP.Core.Models.LightningProtectors.SingleRod;

namespace LP.Core.Services.RD_34_21_122
{
    public static class CombinedProtectionService
    {
        /// <summary>
        /// Builds the double rod protection area of every pair of rods within Lmax of each other according to
        /// RD 34.21.122-87, appendix 3, item 3, paired and outlined as in SN; the union of the pair areas keeps its holes.
        /// Fails when no pair gives an area.
        /// </summary>
        public static OperationResult<CombinedProtectionAreas> GetCombinedProtectionAreas(
            IReadOnlyList<SingleRodLightningProtector> rods,
            LightningProtectionReliability reliability,
            double hx) =>
            ProtectionAreaService.GetCombinedProtectionAreas(rods,
                pair => DoubleRodProtectionService.Calculate(pair, reliability, hx), hx);
    }
}
