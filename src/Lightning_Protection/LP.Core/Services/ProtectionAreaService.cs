using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Combined;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.LightningProtectors.SingleWire;

namespace LP.Core.Services
{
    // builds the protection area outlines of the calculated zones, shared by every methodology
    public static class ProtectionAreaService
    {
        /// <summary>
        /// Builds the outline of a single wire zone from its two circles and their external tangent lines.
        /// </summary>
        public static OperationResult<ProtectionArea> GetSingleWireProtectionArea(SingleWireProtectionArea wireArea)
        {
            try
            {
                if (wireArea == null)
                    return OperationResult<ProtectionArea>.Fail("Protection area cannot be null.");

                var c1 = wireArea.PinPoint1;
                var c2 = wireArea.PinPoint2;
                var r1 = wireArea.Radius1;
                var r2 = wireArea.Radius2;

                if (r1 <= 0 || r2 <= 0)
                    return OperationResult<ProtectionArea>.Fail("Both protection radii must be greater than zero.");

                var d = GeometryService.Get2DDistance(c1, c2);

                if (d == 0)
                    return OperationResult<ProtectionArea>.Fail("The two pinning points cannot be at the same location.");

                if (d <= Math.Abs(r1 - r2))
                    return OperationResult<ProtectionArea>.Fail("One circle is contained within the other; no external tangent exists.");

                // θ — angle of the line of centres relative to the horizontal X axis
                var theta = GeometryService.GetAngleToHorizontal(c1, c2);

                // α — tangent deviation angle: cos(α) = (R1 - R2) / d
                var alpha = GeometryService.GetTangentDeviationAngle(c1, r1, c2, r2);

                // Tangent points on circle 1 (upper: θ+α, lower: θ-α)
                var xt1_upper = c1.X + r1 * Math.Cos(theta + alpha);
                var yt1_upper = c1.Y + r1 * Math.Sin(theta + alpha);

                var xt1_lower = c1.X + r1 * Math.Cos(theta - alpha);
                var yt1_lower = c1.Y + r1 * Math.Sin(theta - alpha);

                // Tangent points on circle 2 (upper: θ+α, lower: θ-α)
                var xt2_upper = c2.X + r2 * Math.Cos(theta + alpha);
                var yt2_upper = c2.Y + r2 * Math.Sin(theta + alpha);

                var xt2_lower = c2.X + r2 * Math.Cos(theta - alpha);
                var yt2_lower = c2.Y + r2 * Math.Sin(theta - alpha);

                var points = new List<ProtectionPoint>
                {
                    // Upper tangent line: from circle 1 to circle 2
                    new ProtectionPoint(new Point3D(xt1_upper, yt1_upper, 0)),
                    new ProtectionPoint(new Point3D(xt2_upper, yt2_upper, 0), radius: r2),
                    // Lower tangent line: from circle 2 back to circle 1
                    new ProtectionPoint(new Point3D(xt2_lower, yt2_lower, 0)),
                    // Close the shape back at circle 1 lower tangent point
                    new ProtectionPoint(new Point3D(xt1_lower, yt1_lower, 0), radius: r1, isLastPoint: true)
                };

                return OperationResult<ProtectionArea>.Ok(new ProtectionArea(points));
            }
            catch (Exception ex)
            {
                return OperationResult<ProtectionArea>.Fail("An unexpected error occurred while building the protection area.", ex);
            }
        }

        /// <summary>
        /// Builds the horizontal section of a double rod zone, one outline around both rods or one per rod.
        /// </summary>
        public static OperationResult<ProtectionArea> GetDoubleRodProtectionArea(DoubleRodProtectionArea area)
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
        /// Builds the double rod protection areas of every pair of rods that work together, skipping the others.
        /// </summary>
        public static OperationResult<CombinedProtectionAreas> GetCombinedProtectionAreas(
            IReadOnlyList<SingleRodLightningProtector> rods,
            Func<DoubleRodLightningProtector, OperationResult<DoubleRodProtectionArea>> calculatePair,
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
                        var calculation = calculatePair(new DoubleRodLightningProtector(rods[i], rods[j]));

                        if (!calculation.IsSuccess)
                        {
                            skipped.Add(new CombinedSkippedPair(i, j, isBeyondLmax: false, calculation.Message));
                            continue;
                        }

                        var area = GetDoubleRodProtectionArea(calculation.Result);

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

        /// <summary>
        /// Builds the section of one rod, drawn out towards the other rod by tangent lines when needed.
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
        /// Builds the section around both rods, joined on each side by tangent lines.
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
