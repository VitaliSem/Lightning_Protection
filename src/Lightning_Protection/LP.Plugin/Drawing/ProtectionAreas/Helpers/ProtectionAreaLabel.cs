using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Multiline label of a protection area.</summary>
public static class ProtectionAreaLabel
{
    private const double Gap = 5.0;

    private static readonly Vector3d CircleDirection = new(Math.Cos(-Math.PI / 4), Math.Sin(-Math.PI / 4), 0);

    /// <summary>
    /// Returns a new label whose nearest corner lies a fixed paper gap from the boundary point, away from the area.
    /// </summary>
    public static MText ToMText(Database db, ProtectionAreaLabelDto dto)
    {
        Vector3d direction = dto.Direction.GetNormal();

        return new MText
        {
            Location = dto.Anchor + direction * (Gap * ScaleHelper.GetScaleFactor(db.Cannoscale)),
            Attachment = GetAttachment(direction),
            Width = 0,
            Contents = string.Join(@"\P", GetLines(dto).Select(TextHelper.EscapeMText)),
        };
    }

    public static ProtectionAreaLabelDto ForArea(ProtectionArea area, ProtectionAreaKind kind, double unitsPerMeter) => kind switch
    {
        ProtectionAreaKind.SingleRod => ForCircle(area, unitsPerMeter),
        ProtectionAreaKind.SingleWire or ProtectionAreaKind.DoubleRod => ForOutline(area, unitsPerMeter),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No label placement for this protection area kind."),
    };

    private static ProtectionAreaLabelDto ForCircle(ProtectionArea area, double unitsPerMeter)
    {
        var circle = area.Points[0];
        var center = ProtectionAreaDrawer.ToPoint3d(circle.Point, unitsPerMeter);

        return new ProtectionAreaLabelDto
        {
            Anchor = center + CircleDirection * ((circle.Radius ?? 0) * unitsPerMeter),
            Direction = CircleDirection,
        };
    }

    private static ProtectionAreaLabelDto ForOutline(ProtectionArea area, double unitsPerMeter)
    {
        Point3d? anchor = null;
        Vector3d direction = default;

        foreach (var outline in ProtectionOutlineService.GetOutlines(area))
        {
            var points = outline.Points;
            var segmentCount = points[points.Count - 1].IsLastPoint ? points.Count : points.Count - 1;
            var centroid = new Point3d(points.Average(p => p.Point.X) * unitsPerMeter, points.Average(p => p.Point.Y) * unitsPerMeter, 0);

            for (var i = 0; i < segmentCount && points.Count > 1; i++)
            {
                if (points[i].Radius.HasValue)
                    continue;

                var middle = Midpoint(Scaled(points[i].Point), Scaled(points[(i + 1) % points.Count].Point));

                if (anchor is not null && !(middle.Y < anchor.Value.Y)) continue;

                anchor = middle;
                direction = middle - centroid;
            }
        }

        if (anchor is null)
            return ForCircle(area, unitsPerMeter);

        return new ProtectionAreaLabelDto
        {
            Anchor = anchor.Value,
            Direction = direction,
        };

        Point3d Scaled(Point3D p) => ProtectionAreaDrawer.ToPoint3d(p, unitsPerMeter);
    }

    public static ProtectionAreaLabelDto ForCombined(IEnumerable<Polyline> outlines)
    {
        Extents3d? extents = null;

        foreach (Polyline outline in outlines)
        {
            Extents3d outlineExtents = outline.GeometricExtents;

            if (extents is Extents3d all)
                outlineExtents.AddExtents(all);

            extents = outlineExtents;
        }

        Point3d min = extents?.MinPoint ?? Point3d.Origin;
        Point3d max = extents?.MaxPoint ?? Point3d.Origin;

        return new ProtectionAreaLabelDto
        {
            Anchor = new Point3d((min.X + max.X) / 2, min.Y, 0),
            Direction = -Vector3d.YAxis,
        };
    }

    private static IEnumerable<string> GetLines(ProtectionAreaLabelDto dto)
    {
        yield return dto.MethodName;
        yield return dto.ProtectorName;
        yield return string.Format(CultureInfo.InvariantCulture, "Pз = {0:0.000}", ReliabilityHelper.ToValue(dto.Reliability));
        yield return string.Format(CultureInfo.InvariantCulture, "hx = {0:0.##} m", dto.HxM);

        if (dto.RxM is not double rx)
            yield break;

        if (dto.Rx2M is double rx2 && Math.Abs(rx2 - rx) >= ToleranceConstants.DisplayedLength)
        {
            yield return string.Format(CultureInfo.InvariantCulture, "rx1 = {0:0.##} m", rx);
            yield return string.Format(CultureInfo.InvariantCulture, "rx2 = {0:0.##} m", rx2);
        }
        else
        {
            yield return string.Format(CultureInfo.InvariantCulture, "rx = {0:0.##} m", rx);
        }
    }

    private static AttachmentPoint GetAttachment(Vector3d direction) => (direction.X >= 0, direction.Y <= 0) switch
    {
        (true, true) => AttachmentPoint.TopLeft,
        (false, true) => AttachmentPoint.TopRight,
        (true, false) => AttachmentPoint.BottomLeft,
        _ => AttachmentPoint.BottomRight,
    };

    private static Point3d Midpoint(Point3d a, Point3d b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2, 0);
}
