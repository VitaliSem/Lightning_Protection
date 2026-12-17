using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Settings;

namespace LP.Plugin.Acad;

public static class TextStyleHelper
{
    /// <summary>Returns the text styles of the drawing that text can use, without shape files and the styles of external references.</summary>
    public static List<DrawingTextStyle> GetTextStyles(Transaction tr, Database db)
    {
        var table = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
        var styles = new List<DrawingTextStyle>();

        foreach (ObjectId id in table)
        {
            var style = (TextStyleTableRecord)tr.GetObject(id, OpenMode.ForRead);

            if (style.IsShapeFile || style.IsDependent)
                continue;

            styles.Add(new DrawingTextStyle
            {
                Name = style.Name,
                Font = string.IsNullOrEmpty(style.FileName) ? style.Font.TypeFace : style.FileName,
            });
        }

        return styles;
    }

    public static string GetName(Transaction tr, ObjectId styleId) =>
        ((TextStyleTableRecord)tr.GetObject(styleId, OpenMode.ForRead)).Name;

    /// <summary>Returns the id of a text style of the drawing, or a null id when it has none of that name.</summary>
    public static ObjectId GetTextStyleId(Transaction tr, Database db, string name)
    {
        var table = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);

        if (string.IsNullOrEmpty(name) || !table.Has(name))
            return ObjectId.Null;

        ObjectId id = table[name];

        return id.IsErased ? ObjectId.Null : id;
    }
}
