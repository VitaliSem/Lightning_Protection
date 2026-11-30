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

    private const double PlacementAngle = -Math.PI / 4;

    /// <summary>
    /// Returns a new, not yet appended label whose top-left corner touches the circle at its bottom right,
    /// so the text runs away from the circle. Make it annotative with <see cref="MakeAnnotative"/> once it is in the database.
    /// </summary>
    public static MText ToMText(Point3d center, double radius, ProtectionAreaLabelDto dto) => new()
    {
        Location = center + new Vector3d(radius * Math.Cos(PlacementAngle), radius * Math.Sin(PlacementAngle), 0),
        Attachment = AttachmentPoint.TopLeft,
        TextHeight = TextHeight,
        Width = 0,
        Contents = string.Join(@"\P",
            Escape(dto.MethodName),
            Escape(dto.ProtectorName),
            string.Format(CultureInfo.InvariantCulture, "Pз = {0:0.000}", ReliabilityHelper.ToValue(dto.Reliability)),
            string.Format(CultureInfo.InvariantCulture, "hx = {0:0.##} m", dto.HxM),
            string.Format(CultureInfo.InvariantCulture, "rx = {0:0.##} m", dto.RxM)),
    };

    /// <summary>
    /// Makes a database-resident label annotative with a fixed paper height and lets it follow every annotation
    /// scale of the drawing.
    /// </summary>
    public static void MakeAnnotative(Database db, MText label)
    {
        AnnotationScale current = db.Cannoscale;

        label.TextHeight = TextHeight * current.DrawingUnits / current.PaperUnits;
        label.Annotative = AnnotativeStates.True;

        ScaleHelper.AddAllScalesToObject(db, label);
    }

    // MText treats backslashes and braces as formatting codes
    private static string Escape(string text) =>
        text.Replace(@"\", @"\\").Replace("{", @"\{").Replace("}", @"\}");
}
