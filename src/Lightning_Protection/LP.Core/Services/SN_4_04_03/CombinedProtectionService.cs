using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Combined;
using LP.Core.Models.LightningProtectors.DoubleRod;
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
            double hx)
        {
            try
            {
                if (rods == null || rods.Count < 2)
                    return OperationResult<CombinedProtectionAreas>.Fail(
                        "A combined protection area needs at least two lightning protectors.");

                var pairs = new List<CombinedPair>();
                var skipped = new List<CombinedSkippedPair>();

                for (var i = 0; i < rods.Count - 1; i++)
                {
                    for (var j = i + 1; j < rods.Count; j++)
                    {
                        var calculation = DoubleRodProtectionService.Calculate(new DoubleRodLightningProtector(rods[i], rods[j]), reliability, hx);

                        if (!calculation.IsSuccess)
                        {
                            skipped.Add(new CombinedSkippedPair(i, j, isBeyondLmax: false, calculation.Message));
                            continue;
                        }

                        var area = DoubleRodProtectionService.GetProtectionArea(calculation.Result);

                        if (!area.IsSuccess)
                        {
                            skipped.Add(new CombinedSkippedPair(i, j, !calculation.Result.IsCombined, area.Message));
                            continue;
                        }

                        pairs.Add(new CombinedPair(i, j, area.Result));
                    }
                }

                if (pairs.Count == 0)
                    return OperationResult<CombinedProtectionAreas>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "None of the {0} pairs of the {1} lightning protectors works as a double rod at hx = {2:0.##} m ({3} farther apart than Lmax).",
                        skipped.Count, rods.Count, hx, skipped.Count(s => s.IsBeyondLmax)));

                var unpaired = Enumerable.Range(0, rods.Count)
                    .Where(i => !pairs.Any(p => p.Index1 == i || p.Index2 == i))
                    .ToList();

                return OperationResult<CombinedProtectionAreas>.Ok(new CombinedProtectionAreas(pairs, skipped, unpaired));
            }
            catch (Exception ex)
            {
                return OperationResult<CombinedProtectionAreas>.Fail(
                    "An unexpected error occurred during the combined double rod calculation.", ex);
            }
        }
    }
}
