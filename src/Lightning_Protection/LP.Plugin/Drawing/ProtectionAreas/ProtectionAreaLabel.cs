using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Helpers;
using LP.Plugin.Acad;
using LP.Plugin.Models;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Multiline label of a protection area: method, protector name, reliability, hx and rx, one value per line,
/// placed outside the circle at its bottom right.
/// </summary>
public static class ProtectionAreaLabel
{
    private const double TextHeight = 2.5;
    private const double Gap = 5.0;

    private const double PlacementAngle = -Math.PI / 4;

    /// <summary>
    /// Returns a new label whose top-left corner lies a fixed paper gap outside the area
    /// at its bottom right. Make it annotative with <see cref="MakeAnnotative"/> once it is in the database.
    /// </summary>
    public static MText ToMText(Database db, ProtectionAreaLabelDto dto)
    {
        var distance = dto.CircleRadius + Gap * GetDrawingUnitsPerPaperUnit(db.Cannoscale);

        return new MText
        {
            Location = dto.CircleCenter + new Vector3d(distance * Math.Cos(PlacementAngle), distance * Math.Sin(PlacementAngle), 0),
            Attachment = AttachmentPoint.TopLeft,
            Width = 0,
            Contents = string.Join(@"\P",
                Escape(dto.MethodName),
                Escape(dto.ProtectorName),
                string.Format(CultureInfo.InvariantCulture, "Pз = {0:0.000}", ReliabilityHelper.ToValue(dto.Reliability)),
                string.Format(CultureInfo.InvariantCulture, "hx = {0:0.##} m", dto.HxM),
                string.Format(CultureInfo.InvariantCulture, "rx = {0:0.##} m", dto.RxM)),
        };
    }

    /// <summary>Makes a database-resident label annotative with a fixed paper height at the current annotation scale only.</summary>
    public static void MakeAnnotative(Database db, MText label)
    {
        AnnotationScale current = db.Cannoscale;

        label.TextHeight = TextHeight * GetDrawingUnitsPerPaperUnit(current);
        label.Annotative = AnnotativeStates.True;

        ScaleHelper.SetSingleObjectScale(db, label, current.Name);
    }

    private static double GetDrawingUnitsPerPaperUnit(AnnotationScale scale) => scale.DrawingUnits / scale.PaperUnits;

    // MText treats backslashes and braces as formatting codes
    private static string Escape(string text) =>
        text.Replace(@"\", @"\\").Replace("{", @"\{").Replace("}", @"\}");
}
