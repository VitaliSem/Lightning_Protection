using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LP.Core.Constants;
using LP.Core.Models.Base;

namespace LP.Core.Services
{
    public static class ProtectionOutlineService
    {
        public static List<ProtectionArea> GetOutlines(ProtectionArea area)
        {
            var outlines = new List<ProtectionArea>();
            var current = new List<ProtectionPoint>();

            foreach (var point in area?.Points ?? new List<ProtectionPoint>())
            {
                current.Add(point);

                if (!point.IsLastPoint)
                    continue;

                outlines.Add(new ProtectionArea(current));
                current = new List<ProtectionPoint>();
            }

            if (current.Count > 0)
                outlines.Add(new ProtectionArea(current));

            return outlines;
        }

        /// <summary>Converts a protection area outline into polyline vertices with bulges.</summary>
        public static OperationResult<List<OutlineVertex>> ToVertices(ProtectionArea area)
        {
            try
            {
                if (area?.Points == null || area.Points.Count < 2)
                    return OperationResult<List<OutlineVertex>>.Fail("The protection area outline needs at least two points.");

                var points = area.Points;
                var n = points.Count;
                var closed = points[n - 1].IsLastPoint;
                var segmentCount = closed ? n : n - 1;
                var centroidX = points.Average(p => p.Point.X);
                var centroidY = points.Average(p => p.Point.Y);

                var vertices = points.Select(p => new OutlineVertex(new Point3D(p.Point.X, p.Point.Y))).ToList();

                for (var i = 0; i < segmentCount; i++)
                {
                    if (!points[i].Radius.HasValue)
                        continue;

                    var radius = points[i].Radius.Value;
                    var start = points[i].Point;
                    var end = points[(i + 1) % n].Point;

                    var error = ValidateArc(start, end, radius, i);

                    if (error != null)
                        return OperationResult<List<OutlineVertex>>.Fail(error);

                    vertices[i].Bulge = GetArcBulge(points, i, closed, radius, centroidX, centroidY);
                }

                return OperationResult<List<OutlineVertex>>.Ok(vertices);
            }
            catch (Exception ex)
            {
                return OperationResult<List<OutlineVertex>>.Fail("An unexpected error occurred while building the protection area outline.", ex);
            }
        }

        private static string ValidateArc(Point3D start, Point3D end, double radius, int index)
        {
            if (radius <= 0)
                return string.Format(CultureInfo.InvariantCulture, "The arc at outline point {0} has no positive radius.", index + 1);

            var chord = GeometryService.Get2DDistance(start, end);

            if (chord < ToleranceConstants.Geometry)
                return string.Format(CultureInfo.InvariantCulture, "The arc at outline point {0} starts and ends at the same point.", index + 1);

            if (chord / 2 > radius + ToleranceConstants.Geometry)
                return string.Format(CultureInfo.InvariantCulture,
                    "The arc at outline point {0} has a radius of {1:0.###}, shorter than half its chord ({2:0.###}).",
                    index + 1, radius, chord / 2);

            return null;
        }

        private static double GetArcBulge(List<ProtectionPoint> points, int i, bool closed, double radius,
            double centroidX, double centroidY)
        {
            var n = points.Count;
            var previous = (i - 1 + n) % n;
            var start = points[i].Point;
            var end = points[(i + 1) % n].Point;
            var chordX = end.X - start.X;
            var chordY = end.Y - start.Y;

            // tangent to the preceding straight segment: exact for external-tangent outlines
            if ((i > 0 || closed) && !points[previous].Radius.HasValue)
            {
                var incomingX = start.X - points[previous].Point.X;
                var incomingY = start.Y - points[previous].Point.Y;

                if (Math.Sqrt(incomingX * incomingX + incomingY * incomingY) > ToleranceConstants.Geometry)
                {
                    var cross = incomingX * chordY - incomingY * chordX;
                    var phi = Math.Atan2(cross, incomingX * chordX + incomingY * chordY);

                    if (Math.Abs(Math.Sin(phi)) > ToleranceConstants.Geometry)
                        return BulgeFromRadius(start, end, radius, Math.Abs(phi) > Math.PI / 2, phi > 0);
                }
            }

            // minor arc (a semicircle when the chord is a diameter) bulging away from the centroid
            var ccw = BulgeFromRadius(start, end, radius, false, true);
            var distanceCcw = DistanceToArcMidpoint(start, end, ccw, centroidX, centroidY);
            var distanceCw = DistanceToArcMidpoint(start, end, -ccw, centroidX, centroidY);

            return distanceCcw >= distanceCw ? ccw : -ccw;
        }

        private static double BulgeFromRadius(Point3D start, Point3D end, double radius, bool largeArc, bool counterClockwise)
        {
            var half = GeometryService.Get2DDistance(start, end) / (2 * radius);
            var sweep = 2 * Math.Asin(Math.Min(half, 1.0));

            if (largeArc)
                sweep = 2 * Math.PI - sweep;

            var bulge = Math.Tan(sweep / 4);

            return counterClockwise ? bulge : -bulge;
        }

        private static double DistanceToArcMidpoint(Point3D start, Point3D end, double bulge, double x, double y)
        {
            var chordX = end.X - start.X;
            var chordY = end.Y - start.Y;
            var length = Math.Sqrt(chordX * chordX + chordY * chordY);

            // the arc midpoint lies bulge * chord / 2 to the right of the chord midpoint
            var midX = start.X + chordX / 2 + chordY / length * bulge * length / 2;
            var midY = start.Y + chordY / 2 - chordX / length * bulge * length / 2;

            return Math.Sqrt((midX - x) * (midX - x) + (midY - y) * (midY - y));
        }
    }
}
