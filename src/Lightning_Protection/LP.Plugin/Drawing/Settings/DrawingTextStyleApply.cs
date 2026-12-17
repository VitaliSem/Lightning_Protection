using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;

namespace LP.Plugin.Drawing.Settings;

/// <summary>Gives the application's texts in the drawing, the protector attributes and the protection area labels, the text style chosen for the drawing.</summary>
public static class DrawingTextStyleApply
{
    /// <summary>Makes the text style current and restyles the protector block's attributes and every area label; the caller commits on success.</summary>
    public static OperationResult<string> Apply(Transaction tr, Database db, string styleName, string protectorBlockName)
    {
        ObjectId styleId = TextStyleHelper.GetTextStyleId(tr, db, styleName);

        if (styleId.IsNull)
            return OperationResult<string>.Fail($"The drawing has no text style \"{styleName}\".");

        db.Textstyle = styleId;

        ObjectId blockId = BlockHelper.GetBlockId(tr, db, protectorBlockName);

        if (!blockId.IsNull)
            BlockAttributeHelper.SetTextStyle(tr, db, blockId, styleId);

        foreach (ObjectId labelId in ProtectionAreaFinder.GetLabelIds(tr, db))
        {
            var label = (MText)tr.GetObject(labelId, OpenMode.ForWrite, false, true);

            if (label.TextStyleId != styleId)
                label.TextStyleId = styleId;
        }

        return OperationResult<string>.Ok(TextStyleHelper.GetName(tr, styleId));
    }
}
