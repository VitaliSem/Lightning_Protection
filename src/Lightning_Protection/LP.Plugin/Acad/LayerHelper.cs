using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Plugin.Models;

namespace LP.Plugin.Acad;

public static class LayerHelper
{
    public static void SetByLayer(Entity entity)
    {
        entity.ColorIndex = 256;
        entity.Linetype = "ByLayer";
        entity.LineWeight = LineWeight.ByLayer;
        entity.Transparency = new Transparency(TransparencyMethod.ByLayer);
    }

    /// <summary>Puts an entity on a layer with ByLayer properties; opens it for write when needed.</summary>
    public static void MoveToLayer(Entity entity, ObjectId layerId)
    {
        if (!entity.IsWriteEnabled)
            entity.UpgradeOpen();

        entity.LayerId = layerId;
        SetByLayer(entity);
    }

    /// <summary>
    /// Renames a layer; fails when the new name is not a valid layer name or another layer already has it.
    /// A change of case only is allowed.
    /// </summary>
    public static void Rename(Transaction tr, Database db, ObjectId layerId, string newName)
    {
        SymbolUtilityServices.ValidateSymbolName(newName, false);

        var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
        var ltr = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForWrite);

        if (lt.Has(newName) && lt[newName] != layerId)
            throw new InvalidOperationException($"The layer \"{newName}\" already exists in the drawing.");

        ltr.Name = newName;
    }

    public static ObjectId GetLayerId(Transaction tr, Database db, string layerName)
    {
        var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

        return lt.Has(layerName) ? lt[layerName] : ObjectId.Null;
    }

    public static bool IsLocked(Transaction tr, ObjectId layerId) =>
        ((LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead)).IsLocked;

    /// <summary>Returns an existing layer or creates it when missing.</summary>
    public static ObjectId EnsureLayer(Transaction tr, Database db, LayerDto layer)
    {
        SymbolUtilityServices.ValidateSymbolName(layer.Name, false);

        var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

        if (lt.Has(layer.Name))
            return lt[layer.Name];

        var ltr = new LayerTableRecord
        {
            Name = layer.Name,
            Color = Color.FromColorIndex(ColorMethod.ByAci, layer.ColorIndex),
            IsPlottable = layer.IsPlottable,
        };

        if (layer.Description is not null)
            ltr.Description = layer.Description;

        lt.UpgradeOpen();
        ObjectId id = lt.Add(ltr);
        tr.AddNewlyCreatedDBObject(ltr, true);
        
        return id;
    }
}
