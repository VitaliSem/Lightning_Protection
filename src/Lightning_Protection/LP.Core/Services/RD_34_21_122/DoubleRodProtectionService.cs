using System;
using System.Globalization;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;

namespace LP.Core.Services.RD_34_21_122
{
    public static class DoubleRodProtectionService
    {
        /// <summary>
        /// Calculates the protection zone parameters of two rods of equal or different height for protection zone A or B
        /// according to RD 34.21.122-87, appendix 3, items 2.1 and 2.2. Rods farther apart than Lmax give a result that
        /// is not combined, so they are treated as single rods.
        /// </summary>
        public static OperationResult<DoubleRodProtectionArea> Calculate(
            DoubleRodLightningProtector protector,
            LightningProtectionReliability reliability,
            double hx)
        {
            try
            {
                if (protector == null)
                    return Fail("Protector cannot be null.");

                if (protector.Rod1 == null || protector.Rod2 == null)
                    return Fail("Both rod protectors must be provided.");

                if (protector.Rod1.Position == null || protector.Rod2.Position == null)
                    return Fail("Both rod positions must be provided.");

                if (protector.Rod1.Height <= 0 || protector.Rod2.Height <= 0)
                    return Fail("Both rod heights must be greater than zero.");

                if (protector.Rod1.Height > 150 || protector.Rod2.Height > 150)
                    return Fail("Rod heights must not exceed 150 m for a double rod; higher rods are calculated as single rods.");

                if (hx < 0)
                    return Fail("Calculation height hx cannot be negative.");

                if (hx >= Math.Min(protector.Rod1.Height, protector.Rod2.Height))
                    return Fail("Calculation height hx must be less than both rod heights.");

                var h1 = protector.Rod1.Height;
                var h2 = protector.Rod2.Height;

                var h01 = SingleRodProtectionService.CalculateConeHeight(h1, reliability);
                var r01 = SingleRodProtectionService.CalculateConeBaseRadius(h1, reliability);
                var h02 = SingleRodProtectionService.CalculateConeHeight(h2, reliability);
                var r02 = SingleRodProtectionService.CalculateConeBaseRadius(h2, reliability);

                var h0 = (h01 + h02) / 2.0;
                var r0 = (r01 + r02) / 2.0;

                var rod1Calc = SingleRodProtectionService.Calculate(protector.Rod1, reliability, hx);
                var rod2Calc = SingleRodProtectionService.Calculate(protector.Rod2, reliability, hx);

                if (!rod1Calc.IsSuccess)
                    return Fail(rod1Calc.Message, rod1Calc.Exception);

                if (!rod2Calc.IsSuccess)
                    return Fail(rod2Calc.Message, rod2Calc.Exception);

                if (rod1Calc.Result.Radius <= 0 && rod2Calc.Result.Radius <= 0)
                    return Fail(string.Format(CultureInfo.InvariantCulture,
                        "At hx = {0:0.##} m the protection cones of both rods (h0 = {1:0.##} m and {2:0.##} m) give no protection area.",
                        hx, h01, h02));

                var l = GeometryService.Get2DDistance(protector.Rod1.Position, protector.Rod2.Position);

                if (l < ToleranceConstants.Geometry)
                    return Fail("The two rods cannot be at the same location.");

                // rods of different height: the limits follow the lower rod (item 2.2)
                var hmin = Math.Min(h1, h2);
                var lmax = CalculateLmax(hmin, reliability);
                var lc = hmin;

                if (l > lmax)
                    return OperationResult<DoubleRodProtectionArea>.Ok(new DoubleRodProtectionArea(
                        rod1Calc.Result, rod2Calc.Result, h0, r0, l, lmax, lc,
                        hc: 0, isCombined: false, rc: 0, rcx: 0, lx1: 0, lx2: 0));

                double hc, rc;

                if (Math.Abs(h1 - h2) < ToleranceConstants.Geometry)
                {
                    hc = CalculateIntermediateHeight(h1, l, reliability);
                    // zone A, 2h < L <= 4h: rc shrinks with the distance
                    rc = reliability == LightningProtectionReliability.P0_995 && l > 2 * h1
                        ? r01 * (1 - 0.2 * (l - 2 * h1) / h1)
                        : r01;
                }
                else
                {
                    hc = (CalculateIntermediateHeight(h1, l, reliability) + CalculateIntermediateHeight(h2, l, reliability)) / 2.0;
                    rc = r0;
                }

                double rcx, lx1, lx2;

                if (hx < hc)
                {
                    rcx = rc * (hc - hx) / hc;
                    lx1 = lx2 = l / 2.0;
                }
                else
                {
                    rcx = 0;
                    lx1 = SN_4_04_03.DoubleRodProtectionService.CalculateSectionLength(l, h01, hc, hx);
                    lx2 = SN_4_04_03.DoubleRodProtectionService.CalculateSectionLength(l, h02, hc, hx);
                }

                return OperationResult<DoubleRodProtectionArea>.Ok(new DoubleRodProtectionArea(
                    rod1Calc.Result, rod2Calc.Result, h0, r0, l, lmax, lc,
                    hc, isCombined: true, rc, rcx, lx1, lx2));
            }
            catch (Exception ex)
            {
                return OperationResult<DoubleRodProtectionArea>.Fail(
                    "An unexpected error occurred during double rod calculation.", ex);
            }
        }

        public static double CalculateIntermediateHeight(double h, double l, LightningProtectionReliability reliability)
        {
            var h0 = SingleRodProtectionService.CalculateConeHeight(h, reliability);

            if (l <= h)
                return h0;

            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    return h0 - (0.17 + 3e-4 * h) * (l - h);

                case LightningProtectionReliability.P0_950:
                    return h0 - 0.14 * (l - h);

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }

        private static double CalculateLmax(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    return 4 * h;

                case LightningProtectionReliability.P0_950:
                    return 6 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }

        private static OperationResult<DoubleRodProtectionArea> Fail(string message, Exception exception = null) =>
            OperationResult<DoubleRodProtectionArea>.Fail(message, exception);
    }
}
