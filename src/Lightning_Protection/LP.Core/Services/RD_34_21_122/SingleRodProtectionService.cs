using System;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleRod;

namespace LP.Core.Services.RD_34_21_122
{
    public static class SingleRodProtectionService
    {
        /// <summary>
        /// Calculates the protection radius at height hx of a single rod lightning protector for protection zone A or B
        /// according to RD 34.21.122-87, appendix 3, items 1.1 (up to 150 m) and 1.2 (150 to 600 m).
        /// </summary>
        public static OperationResult<SingleRodProtectionArea> Calculate(
            SingleRodLightningProtector protector,
            LightningProtectionReliability reliability,
            double hx)
        {
            try
            {
                if (protector == null)
                    return OperationResult<SingleRodProtectionArea>.Fail("Protector cannot be null.");

                var h = protector.Height;

                if (h <= 0)
                    return OperationResult<SingleRodProtectionArea>.Fail("Protector height must be greater than zero.");

                if (h >= 600)
                    return OperationResult<SingleRodProtectionArea>.Fail("Protector height must be less than 600 m.");

                if (hx < 0)
                    return OperationResult<SingleRodProtectionArea>.Fail("Calculation height hx cannot be negative.");

                if (hx >= h)
                    return OperationResult<SingleRodProtectionArea>.Fail("Calculation height hx must be less than the protector height.");

                var h0 = CalculateConeHeight(h, reliability);

                if (hx >= h0)
                    return OperationResult<SingleRodProtectionArea>.Ok(new SingleRodProtectionArea(protector.Position, 0));

                var r0 = CalculateConeBaseRadius(h, reliability);

                // zone A above 150 m: item 1.2 as printed, its first factor is h0 instead of r0, so rx = h0 - hx
                var rx = reliability == LightningProtectionReliability.P0_995 && h > 150
                    ? h0 - hx
                    : r0 * (h0 - hx) / h0;

                return OperationResult<SingleRodProtectionArea>.Ok(new SingleRodProtectionArea(protector.Position, rx));
            }
            catch (Exception ex)
            {
                return OperationResult<SingleRodProtectionArea>.Fail("An unexpected error occurred during calculation.", ex);
            }
        }

        public static double CalculateConeHeight(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    if (h <= 150)
                        return 0.85 * h;
                    // 150 < h < 600
                    return (0.85 - 1.7e-3 * (h - 150)) * h;

                case LightningProtectionReliability.P0_950:
                    if (h <= 150)
                        return 0.92 * h;
                    // 150 < h < 600
                    return (0.92 - 0.8e-3 * (h - 150)) * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }

        public static double CalculateConeBaseRadius(double h, LightningProtectionReliability reliability)
        {
            switch (reliability)
            {
                case LightningProtectionReliability.P0_995:
                    if (h <= 150)
                        return (1.1 - 0.002 * h) * h;
                    // 150 < h < 600
                    return (0.8 - 1.8e-3 * (h - 150)) * h;

                case LightningProtectionReliability.P0_950:
                    if (h <= 150)
                        return 1.5 * h;
                    // 150 < h < 600
                    return 225;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "The reliability is not a protection zone of RD 34.21.122-87.");
            }
        }
    }
}
