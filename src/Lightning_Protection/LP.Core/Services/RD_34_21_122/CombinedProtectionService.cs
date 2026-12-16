using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Combined;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;

namespace LP.Core.Services.RD_34_21_122
{
    public static class CombinedProtectionService
    {
        /// <summary>
        /// Builds the double rod protection area of every pair of neighbouring rods of a multiple rod protector according to
        /// RD 34.21.122-87, appendix 3, item 3, the closing pair included; pairs farther apart than Lmax or without an area
        /// at hx are skipped. Fails when no pair gives an area.
        /// </summary>
        public static OperationResult<CombinedProtectionAreas> GetCombinedProtectionAreas(
            IReadOnlyList<SingleRodLightningProtector> rods,
            ProtectionZoneType zone,
            double hx)
        {
            try
            {
                if (rods == null || rods.Count < 3)
                    return OperationResult<CombinedProtectionAreas>.Fail(
                        "A multiple rod protector needs at least three lightning protectors.");

                var pairs = new List<CombinedPair>();
                var skipped = new List<CombinedSkippedPair>();

                for (var i = 0; i < rods.Count; i++)
                {
                    var j = (i + 1) % rods.Count;
                    var calculation = CalculateNeighbourPair(rods, i, zone, hx);

                    if (!calculation.IsSuccess)
                    {
                        skipped.Add(new CombinedSkippedPair(i, j, isBeyondLmax: false, calculation.Message));
                        continue;
                    }

                    var area = SN_4_04_03.DoubleRodProtectionService.GetProtectionArea(calculation.Result);

                    if (!area.IsSuccess)
                    {
                        skipped.Add(new CombinedSkippedPair(i, j, !calculation.Result.IsCombined, area.Message));
                        continue;
                    }

                    pairs.Add(new CombinedPair(i, j, area.Result));
                }

                if (pairs.Count == 0)
                    return OperationResult<CombinedProtectionAreas>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "None of the {0} neighbouring pairs of the {1} lightning protectors works as a double rod at hx = {2:0.##} m ({3} farther apart than Lmax).",
                        skipped.Count, rods.Count, hx, skipped.Count(s => s.IsBeyondLmax)));

                var unpaired = Enumerable.Range(0, rods.Count)
                    .Where(i => !pairs.Any(p => p.Index1 == i || p.Index2 == i))
                    .ToList();

                return OperationResult<CombinedProtectionAreas>.Ok(new CombinedProtectionAreas(pairs, skipped, unpaired));
            }
            catch (Exception ex)
            {
                return OperationResult<CombinedProtectionAreas>.Fail(
                    "An unexpected error occurred during the multiple rod calculation.", ex);
            }
        }

        /// <summary>
        /// Checks whether the area inside a multiple rod protector is protected at hx: every pair of neighbouring rods, the
        /// closing pair included, must work as a double rod with a positive intermediate width. Fails when a pair cannot be
        /// calculated.
        /// </summary>
        public static OperationResult<bool> IsInteriorProtected(
            IReadOnlyList<SingleRodLightningProtector> rods,
            ProtectionZoneType zone,
            double hx)
        {
            try
            {
                if (rods == null || rods.Count < 3)
                    return OperationResult<bool>.Fail(
                        "A multiple rod protector needs at least three lightning protectors.");

                for (var i = 0; i < rods.Count; i++)
                {
                    var calculation = CalculateNeighbourPair(rods, i, zone, hx);

                    if (!calculation.IsSuccess)
                        return OperationResult<bool>.Fail(string.Format(CultureInfo.InvariantCulture,
                            "Pair {0}-{1}: {2}", i + 1, (i + 1) % rods.Count + 1, calculation.Message), calculation.Exception);

                    if (!calculation.Result.IsCombined || calculation.Result.Rcx <= 0)
                        return OperationResult<bool>.Ok(false);
                }

                return OperationResult<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                return OperationResult<bool>.Fail(
                    "An unexpected error occurred during the multiple rod calculation.", ex);
            }
        }

        private static OperationResult<DoubleRodProtectionArea> CalculateNeighbourPair(
            IReadOnlyList<SingleRodLightningProtector> rods, int index, ProtectionZoneType zone, double hx)
        {
            var next = rods[(index + 1) % rods.Count];

            return DoubleRodProtectionService.Calculate(new DoubleRodLightningProtector(rods[index], next), zone, hx);
        }
    }
}
