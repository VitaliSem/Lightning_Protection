using System;
using System.Globalization;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;

namespace LP.Core.Services.SN_4_04_03
{
    public static class DoubleRodProtectionService
    {
        /// <summary>
        /// Calculates the combined protection zone parameters for a double rod protector.
        /// </summary>
        /// <param name="protector">The double rod lightning protector.</param>
        /// <param name="reliability">The required lightning protection reliability level.</param>
        /// <param name="hx">The height at which the protection is calculated.</param>
        /// <returns>OperationResult containing the DoubleRodProtectionArea at height hx.</returns>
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
                    return Fail("Rod heights must not exceed 150 m.");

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

                // rods of different height: the smaller of the two Lmax and Lc values
                var lmax = Math.Min(CalculateLmax(h1, reliability), CalculateLmax(h2, reliability));
                var lc = Math.Min(CalculateLc(h1, reliability), CalculateLc(h2, reliability));

                if (l > lmax)
                    return OperationResult<DoubleRodProtectionArea>.Ok(new DoubleRodProtectionArea(
                        rod1Calc.Result, rod2Calc.Result, h0, r0, l, lmax, lc,
                        hc: 0, isCombined: false, rc: 0, rcx: 0, lx1: 0, lx2: 0));

                var hc = l <= lc ? h0 : (lmax - l) / (lmax - lc) * h0;

                var rc = r0;

                double rcx, lx1, lx2;

                if (hx < hc)
                {
                    rcx = rc * (hc - hx) / hc;
                    lx1 = lx2 = l / 2.0;
                }
                else
                {
                    rcx = 0;
                    lx1 = CalculateSectionLength(l, h01, hc, hx);
                    lx2 = CalculateSectionLength(l, h02, hc, hx);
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

        public static double CalculateSectionLength(double l, double h0, double hc, double hx) =>
            h0 > hx ? l * (h0 - hx) / (2.0 * (h0 - hc)) : 0;

        private static double CalculateLmax(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_900:
                    if (h <= 30) return 5.75 * h;
                    if (h <= 100) return (5.75 - 3.57e-3 * (h - 30)) * h;
                    return 5.5 * h;

                case LightningProtectionReliability.P0_990:
                    if (h <= 30) return 4.75 * h;
                    if (h <= 100) return (4.75 - 3.57e-3 * (h - 30)) * h;
                    return 4.5 * h;

                case LightningProtectionReliability.P0_999:
                    if (h <= 30) return 4.25 * h;
                    if (h <= 100) return (4.25 - 3.57e-3 * (h - 30)) * h;
                    return 4.0 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }

        private static double CalculateLc(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_900:
                    return 2.5 * h;

                case LightningProtectionReliability.P0_990:
                    if (h <= 30) return 2.25 * h;
                    if (h <= 100) return (2.25 - 1.07e-2 * (h - 30)) * h;
                    return 1.5 * h;

                case LightningProtectionReliability.P0_999:
                    if (h <= 30) return 2.25 * h;
                    if (h <= 100) return (2.25 - 1.07e-2 * (h - 30)) * h;
                    return 1.5 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }

        private static OperationResult<DoubleRodProtectionArea> Fail(string message, Exception exception = null)
            => OperationResult<DoubleRodProtectionArea>.Fail(message, exception);
    }
}
