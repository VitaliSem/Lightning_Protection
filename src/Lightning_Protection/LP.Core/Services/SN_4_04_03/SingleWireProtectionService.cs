using System;
using System.Globalization;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleWire;

namespace LP.Core.Services.SN_4_04_03
{
    public static class SingleWireProtectionService
    {
        /// <summary>
        /// Calculates the protection area for a single wire lightning protector
        /// at a specified height for both pinning points, according to Table 10.2.
        /// </summary>
        /// <param name="protector">The single wire lightning protector.</param>
        /// <param name="reliability">The required lightning protection reliability level.</param>
        /// <param name="hx">The height at which the protection radii are calculated.</param>
        /// <returns>OperationResult containing the SingleWireProtectionArea.</returns>
        public static OperationResult<SingleWireProtectionArea> Calculate(
            SingleWireLightningProtector protector,
            LightningProtectionReliability reliability,
            double hx)
        {
            try
            {
                if (protector == null)
                    return OperationResult<SingleWireProtectionArea>.Fail("Protector cannot be null.");

                if (protector.Height1 <= 0 || protector.Height2 <= 0)
                    return OperationResult<SingleWireProtectionArea>.Fail("Protector heights must be greater than zero.");

                if (protector.Height1 > 150 || protector.Height2 > 150)
                    return OperationResult<SingleWireProtectionArea>.Fail("Protector heights exceed maximum supported value of 150 m.");

                if (hx < 0)
                    return OperationResult<SingleWireProtectionArea>.Fail("Calculation height hx cannot be negative.");

                if (hx >= protector.Height1 || hx >= protector.Height2)
                    return OperationResult<SingleWireProtectionArea>.Fail("Calculation height hx must be less than both protector heights.");

                double rx1 = CalculateRadius(protector.Height1, reliability, hx);
                double rx2 = CalculateRadius(protector.Height2, reliability, hx);

                // the wire area needs a radius at both pinning points: hx at or above the cone height h0 of either one leaves no area
                if (rx1 == 0 || rx2 == 0)
                {
                    double h = rx1 == 0 ? protector.Height1 : protector.Height2;

                    return OperationResult<SingleWireProtectionArea>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "At hx = {0:0.##} m the protection radius at pinning point {1} is zero (hx is not below its cone height h0 = {2:0.##} m); no protection area exists.",
                        hx, rx1 == 0 ? 1 : 2, CalculateConeHeight(h, reliability)));
                }

                var area = new SingleWireProtectionArea(protector.PinPoint1, rx1, protector.PinPoint2, rx2);

                return OperationResult<SingleWireProtectionArea>.Ok(area);
            }
            catch (Exception ex)
            {
                return OperationResult<SingleWireProtectionArea>.Fail("An unexpected error occurred during calculation.", ex);
            }
        }

        private static double CalculateRadius(double h, LightningProtectionReliability reliability, double hx)
        {
            var h0 = CalculateConeHeight(h, reliability);
            
            if (hx >= h0)
                return 0;

            var r0 = CalculateConeBaseRadius(h, reliability);
            return r0 * (h0 - hx) / h0;
        }

        private static double CalculateConeHeight(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_900:
                    // h0 = 0.87h for all ranges (0..150]
                    return 0.87 * h;

                case LightningProtectionReliability.P0_990:
                    // h0 = 0.8h for all ranges (0..150]
                    return 0.8 * h;

                case LightningProtectionReliability.P0_999:
                    if (h <= 30)
                        return 0.75 * h;
                    if (h <= 100)
                        return (0.75 - 4.28e-4 * (h - 30)) * h;
                    // 100 < h <= 150
                    return (0.72 - 1e-3 * (h - 100)) * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }

        private static double CalculateConeBaseRadius(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_900:
                    // r0 = 1.5h for all ranges (0..150]
                    return 1.5 * h;

                case LightningProtectionReliability.P0_990:
                    if (h <= 30)
                        return 0.95 * h;
                    if (h <= 100)
                        return (0.95 - 7.14e-4 * (h - 30)) * h;
                    // 100 < h <= 150
                    return (0.9 - 1e-3 * (h - 100)) * h;

                case LightningProtectionReliability.P0_999:
                    if (h <= 30)
                        return 0.7 * h;
                    if (h <= 100)
                        return (0.7 - 1.43e-3 * (h - 30)) * h;
                    // 100 < h <= 150
                    return (0.6 - 1e-3 * (h - 100)) * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }
    }
}
