using System;
using System.Globalization;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleWire;

namespace LP.Core.Services.RD_34_21_122
{
    public static class SingleWireProtectionService
    {
        /// <summary>
        /// Calculates the protection radii at height hx at both suspension points of a single wire lightning protector for
        /// protection zone A or B according to RD 34.21.122-87, appendix 3, item 4. The protector heights are the support
        /// heights; the wire height at each support is lowered by the sag correction of the span.
        /// </summary>
        public static OperationResult<SingleWireProtectionArea> Calculate(
            SingleWireLightningProtector protector,
            LightningProtectionReliability reliability,
            double hx)
        {
            try
            {
                if (protector == null)
                    return OperationResult<SingleWireProtectionArea>.Fail("Protector cannot be null.");

                if (protector.PinPoint1 == null || protector.PinPoint2 == null)
                    return OperationResult<SingleWireProtectionArea>.Fail("Both pinning points must be provided.");

                var span = GeometryService.Get2DDistance(protector.PinPoint1, protector.PinPoint2);

                if (span < ToleranceConstants.Geometry)
                    return OperationResult<SingleWireProtectionArea>.Fail("The two pinning points cannot be at the same location.");

                if (span >= 150)
                    return OperationResult<SingleWireProtectionArea>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "The wire span of {0:0.##} m is not less than 150 m; the sag correction is defined only for shorter spans.",
                        span));

                var sag = CalculateSagCorrection(span);
                var h1 = protector.Height1 - sag;
                var h2 = protector.Height2 - sag;

                if (h1 <= 0 || h2 <= 0)
                    return OperationResult<SingleWireProtectionArea>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "Support heights must exceed the wire sag correction of {0:0.##} m.", sag));

                if (h1 > 150 || h2 > 150)
                    return OperationResult<SingleWireProtectionArea>.Fail("Wire heights exceed maximum supported value of 150 m.");

                if (hx < 0)
                    return OperationResult<SingleWireProtectionArea>.Fail("Calculation height hx cannot be negative.");

                if (hx >= h1 || hx >= h2)
                    return OperationResult<SingleWireProtectionArea>.Fail("Calculation height hx must be less than both wire heights.");

                var rx1 = CalculateRadius(h1, reliability, hx);
                var rx2 = CalculateRadius(h2, reliability, hx);

                // the wire area needs a radius at both pinning points: hx at or above the cone height h0 of either one leaves no area
                if (rx1 == 0 || rx2 == 0)
                {
                    var h = rx1 == 0 ? h1 : h2;

                    return OperationResult<SingleWireProtectionArea>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "At hx = {0:0.##} m the protection radius at pinning point {1} is zero (hx is not below its cone height h0 = {2:0.##} m); no protection area exists.",
                        hx, rx1 == 0 ? 1 : 2, CalculateConeHeight(h, reliability)));
                }

                return OperationResult<SingleWireProtectionArea>.Ok(
                    new SingleWireProtectionArea(protector.PinPoint1, rx1, protector.PinPoint2, rx2));
            }
            catch (Exception ex)
            {
                return OperationResult<SingleWireProtectionArea>.Fail("An unexpected error occurred during calculation.", ex);
            }
        }

        public static double CalculateSagCorrection(double span) => span < 120 ? 2 : 3;

        private static double CalculateRadius(double h, LightningProtectionReliability reliability, double hx)
        {
            var h0 = CalculateConeHeight(h, reliability);

            if (hx >= h0)
                return 0;

            return CalculateConeBaseRadius(h, reliability) * (h0 - hx) / h0;
        }

        public static double CalculateConeHeight(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    return 0.85 * h;

                case LightningProtectionReliability.P0_950:
                    return 0.92 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }

        public static double CalculateConeBaseRadius(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    return (1.35 - 0.0025 * h) * h;

                case LightningProtectionReliability.P0_950:
                    return 1.7 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }
    }
}
