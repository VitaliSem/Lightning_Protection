using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Helpers;
using LP.Plugin.Acad;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Multiline label of a protection area: method, protector name(s), reliability, hx and rx, one value per line,
/// placed outside the area next to a point of its boundary.
/// </summary>
public static class ProtectionAreaLabel
{
    private const double TextHeight = 2.5;
    private const double Gap = 5.0;

    private static readonly Vector3d CircleDirection = new(Math.Cos(-Math.PI / 4), Math.Sin(-Math.PI / 4), 0);

    /// <summary>
    /// Returns a new label whose nearest corner lies a fixed paper gap from the boundary point, away from the area.
    /// Make it annotative with <see cref="MakeAnnotative"/> once it is in the database.
    /// </summary>
    public static MText ToMText(Database db, ProtectionAreaLabelDto dto)
    {
        Vector3d direction = dto.Direction.GetNormal();

        return new MText
        {
            Location = dto.Anchor + direction * (Gap * GetDrawingUnitsPerPaperUnit(db.Cannoscale)),
            Attachment = GetAttachment(direction),
            Width = 0,
            Contents = string.Join(@"\P", GetLines(dto).Select(Escape)),
        };
    }

    public static ProtectionAreaLabelDto ForCircle(Point3d center, double radius) => new()
    {
        Anchor = center + CircleDirection * radius,
        Direction = CircleDirection,
    };

    /// <summary>Makes a database-resident label annotative with a fixed paper height at the current annotation scale only.</summary>
    public static void MakeAnnotative(Database db, MText label)
    {
        AnnotationScale current = db.Cannoscale;

        label.TextHeight = TextHeight * GetDrawingUnitsPerPaperUnit(current);
        label.Annotative = AnnotativeStates.True;

        ScaleHelper.SetSingleObjectScale(db, label, current.Name);
    }

    private static IEnumerable<string> GetLines(ProtectionAreaLabelDto dto)
    {
        yield return dto.MethodName;
        yield return dto.ProtectorName;
        yield return string.Format(CultureInfo.InvariantCulture, "Pз = {0:0.000}", ReliabilityHelper.ToValue(dto.Reliability));
        yield return string.Format(CultureInfo.InvariantCulture, "hx = {0:0.##} m", dto.HxM);

        if (dto.Rx2M is double rx2 && Math.Round(rx2, 2) != Math.Round(dto.RxM, 2))
        {
            yield return string.Format(CultureInfo.InvariantCulture, "rx1 = {0:0.##} m", dto.RxM);
            yield return string.Format(CultureInfo.InvariantCulture, "rx2 = {0:0.##} m", rx2);
        }
        else
        {
            yield return string.Format(CultureInfo.InvariantCulture, "rx = {0:0.##} m", dto.RxM);
        }
    }

    // the corner facing the area, so the text grows away from it
    private static AttachmentPoint GetAttachment(Vector3d direction) => (direction.X >= 0, direction.Y <= 0) switch
    {
        (true, true) => AttachmentPoint.TopLeft,
        (false, true) => AttachmentPoint.TopRight,
        (true, false) => AttachmentPoint.BottomLeft,
        _ => AttachmentPoint.BottomRight,
    };

    private static double GetDrawingUnitsPerPaperUnit(AnnotationScale scale) => scale.DrawingUnits / scale.PaperUnits;

    // MText treats backslashes and braces as formatting codes
    private static string Escape(string text) =>
        text.Replace(@"\", @"\\").Replace("{", @"\{").Replace("}", @"\}");
}
