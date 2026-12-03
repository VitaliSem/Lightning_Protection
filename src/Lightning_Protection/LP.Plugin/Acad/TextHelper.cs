using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Acad;

public static class TextHelper
{
    public const double TextHeight = 2.5;

    /// <summary>Makes a database-resident text annotative with a fixed paper height at the current annotation scale only.</summary>
    public static void MakeAnnotative(Database db, MText text, double paperHeight = TextHeight)
    {
        AnnotationScale current = db.Cannoscale;

        // the height is set in model units at the current scale; AutoCAD derives the paper height from it
        text.TextHeight = paperHeight * ScaleHelper.GetScaleFactor(current);
        text.Annotative = AnnotativeStates.True;

        ScaleHelper.SetSingleObjectScale(db, text, current.Name);
    }

    // MText treats backslashes and braces as formatting codes
    public static string EscapeMText(string text) =>
        text.Replace(@"\", @"\\").Replace("{", @"\{").Replace("}", @"\}");
}
