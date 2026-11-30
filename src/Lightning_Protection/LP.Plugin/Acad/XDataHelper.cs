using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Acad;

public static class XDataHelper
{
    public static void EnsureRegApp(Transaction tr, Database db, string appName)
    {
        var rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);

        if (rat.Has(appName))
            return;

        var ratr = new RegAppTableRecord { Name = appName };

        rat.UpgradeOpen();
        rat.Add(ratr);
        tr.AddNewlyCreatedDBObject(ratr, true);
    }

    /// <summary>Returns the extended data values of the application without its name, or null when the object has none.</summary>
    public static TypedValue[]? GetValues(DBObject obj, string appName)
    {
        using ResultBuffer? rb = obj.GetXDataForApplication(appName);

        return rb?.AsArray().Skip(1).ToArray();
    }

    /// <summary>Replaces the extended data of the application on the object; the application must be registered.</summary>
    public static void SetValues(DBObject obj, string appName, IEnumerable<TypedValue> values)
    {
        using var rb = new ResultBuffer(
            new[] { new TypedValue((int)DxfCode.ExtendedDataRegAppName, appName) }.Concat(values).ToArray());

        obj.XData = rb;
    }
}
