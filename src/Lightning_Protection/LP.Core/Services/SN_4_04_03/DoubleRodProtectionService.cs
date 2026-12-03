using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Builds the horizontal section of a double rod zone: one closed outline around both rods below hc, otherwise
        /// a closed outline per rod (a circle, or a circle drawn out towards the other rod by tangent lines) one after
        /// the other in the same point list. Fails when the rods are too far apart to work together.
        /// </summary>
        public static OperationResult<ProtectionArea> GetProtectionArea(DoubleRodProtectionArea area)
        {
            try
            {
                if (area == null)
                    return OperationResult<ProtectionArea>.Fail("Protection area cannot be null.");

                if (!area.IsCombined)
                    return OperationResult<ProtectionArea>.Fail(string.Format(CultureInfo.InvariantCulture,
                        "The lightning protectors are {0:0.##} m apart, farther than Lmax = {1:0.##} m, so they do not work together as a double rod; build a single rod protection area for each of them.",
                        area.L, area.Lmax));

                var frame = new AxisFrame(area.Rod1Area.Center, area.Rod2Area.Center);
                var l = GeometryService.Get2DDistance(area.Rod1Area.Center, area.Rod2Area.Center);
                var rx1 = area.Rod1Area.Radius;
                var rx2 = area.Rod2Area.Radius;

                var points = new List<ProtectionPoint>();

                if (area.Rcx > 0)
                {
                    points.AddRange(BuildCombinedOutline(frame, l, rx1, rx2, area.Rcx));
                }
                else
                {
                    if (rx1 > 0)
                        points.AddRange(BuildRodOutline(frame, 0, rx1, area.Lx1, towards: 1));

                    if (rx2 > 0)
                        points.AddRange(BuildRodOutline(frame, l, rx2, area.Lx2, towards: -1));
                }

                if (points.Count == 0)
                    return OperationResult<ProtectionArea>.Fail("The double rod gives no protection area at this height.");

                return OperationResult<ProtectionArea>.Ok(new ProtectionArea(points));
            }
            catch (Exception ex)
            {
                return OperationResult<ProtectionArea>.Fail(
                    "An unexpected error occurred while building the protection area.", ex);
            }
        }

        /// <summary>
        /// Builds the section of one rod: its circle, drawn out by two tangent lines to the point on the axis
        /// at lx towards the other rod when that point lies outside the circle.
        /// </summary>
        private static List<ProtectionPoint> BuildRodOutline(AxisFrame frame, double centerX, double radius, double lx, int towards)
        {
            if (lx <= radius + ToleranceConstants.Geometry)
                return Circle(frame.ToWorld(centerX, 0), radius);

            var beta = Math.Acos(radius / lx);
            var tangentX = centerX + towards * radius * Math.Cos(beta);
            var tangentY = radius * Math.Sin(beta);

            return new List<ProtectionPoint>
            {
                new ProtectionPoint(frame.ToWorld(centerX + towards * lx, 0)),
                new ProtectionPoint(frame.ToWorld(tangentX, tangentY), radius: radius),
                new ProtectionPoint(frame.ToWorld(tangentX, -tangentY), isLastPoint: true)
            };
        }

        /// <summary>
        /// Builds the section around both rods: the circles rx1 and rx2 joined on each side by tangent lines
        /// through the point at rcx from the middle of the axis, or by the common tangent of the circles
        /// when that point lies inside one of them.
        /// </summary>
        private static List<ProtectionPoint> BuildCombinedOutline(AxisFrame frame, double l, double rx1, double rx2, double rcx)
        {
            // one circle inside the other: the larger one is the whole section
            if (l <= Math.Abs(rx1 - rx2) + ToleranceConstants.Geometry)
                return rx1 >= rx2 ? Circle(frame.ToWorld(0, 0), rx1) : Circle(frame.ToWorld(l, 0), rx2);

            Point3D upper1, upperMiddle, upper2, lower1, lowerMiddle, lower2;
            GetSide(l, rx1, rx2, rcx, 1, out upper1, out upperMiddle, out upper2);
            GetSide(l, rx1, rx2, rcx, -1, out lower1, out lowerMiddle, out lower2);

            // a rod with no radius at hx is a corner of the outline
            var points = new List<ProtectionPoint> { new ProtectionPoint(frame.ToWorld(upper1)) };

            if (upperMiddle != null)
                points.Add(new ProtectionPoint(frame.ToWorld(upperMiddle)));

            points.Add(new ProtectionPoint(frame.ToWorld(upper2), rx2 > 0 ? rx2 : (double?)null));

            if (rx2 > 0)
                points.Add(new ProtectionPoint(frame.ToWorld(lower2)));

            if (lowerMiddle != null)
                points.Add(new ProtectionPoint(frame.ToWorld(lowerMiddle)));

            if (rx1 > 0)
                points.Add(new ProtectionPoint(frame.ToWorld(lower1), rx1));

            points[points.Count - 1].IsLastPoint = true;

            return points;
        }

        // one side of the combined section in the axis frame (rod 1 at the origin, rod 2 at (l, 0)); side 1 is above the axis
        private static void GetSide(double l, double rx1, double rx2, double rcx, int side,
            out Point3D tangent1, out Point3D middle, out Point3D tangent2)
        {
            var center1 = new Point3D(0, 0, 0);
            var center2 = new Point3D(l, 0, 0);
            middle = new Point3D(l / 2.0, side * rcx, 0);

            tangent1 = GeometryService.GetTangentPoint(middle, center1, rx1, counterClockwise: side > 0);
            tangent2 = GeometryService.GetTangentPoint(middle, center2, rx2, counterClockwise: side < 0);

            if (tangent1 != null && tangent2 != null)
                return;

            // the middle point is inside a circle: the common external tangent of the two circles
            var alpha = side * GeometryService.GetTangentDeviationAngle(center1, rx1, center2, rx2);

            middle = null;
            tangent1 = new Point3D(rx1 * Math.Cos(alpha), rx1 * Math.Sin(alpha), 0);
            tangent2 = new Point3D(l + rx2 * Math.Cos(alpha), rx2 * Math.Sin(alpha), 0);
        }

        private static List<ProtectionPoint> Circle(Point3D center, double radius) =>
            new List<ProtectionPoint> { new ProtectionPoint(center, radius, isLastPoint: true) };

        private static double CalculateSectionLength(double l, double h0, double hc, double hx) =>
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
                    if (h <= 100) return (2.25 - 1.007e-2 * (h - 30)) * h;
                    return 1.5 * h;

                case LightningProtectionReliability.P0_999:
                    if (h <= 30) return 2.25 * h;
                    if (h <= 100) return (2.25 - 1.007e-2 * (h - 30)) * h;
                    return 1.5 * h;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reliability), "Unknown reliability level.");
            }
        }

        private static OperationResult<DoubleRodProtectionArea> Fail(string message, Exception exception = null)
            => OperationResult<DoubleRodProtectionArea>.Fail(message, exception);

        // the plan frame with rod 1 at the origin and rod 2 on the positive x axis
        private sealed class AxisFrame
        {
            private readonly Point3D _origin;
            private readonly double _cos;
            private readonly double _sin;

            public AxisFrame(Point3D rod1, Point3D rod2)
            {
                var angle = GeometryService.GetAngleToHorizontal(rod1, rod2);
                _origin = rod1;
                _cos = Math.Cos(angle);
                _sin = Math.Sin(angle);
            }

            public Point3D ToWorld(Point3D local) => ToWorld(local.X, local.Y);

            public Point3D ToWorld(double x, double y) =>
                new Point3D(_origin.X + x * _cos - y * _sin, _origin.Y + x * _sin + y * _cos, 0);
        }
    }
}
