using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;

namespace LP.Plugin.Drawing.Settings;

/// <summary>Renames the drawing layers of lightning protectors and protection areas when their names change in the settings.</summary>
public static class BuildingLayerRename
{
    /// <summary>
    /// Renames each old layer that holds objects of its kind (protector references for the protector layers, area
    /// outlines or area labels) to its new name; a missing layer, or one without such objects, is left as it is.
    /// Fails, renaming nothing, when a new name is already taken by another layer. Returns the renames made.
    /// The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<IReadOnlyList<LayerRename>> Rename(Transaction tr, Database db, IReadOnlyList<LayerRename> renames, string protectorBlockName)
    {
        var used = GetUsedLayerIds(tr, db, protectorBlockName);
        var toRename = new List<(LayerRename Rename, ObjectId LayerId)>();

        foreach (LayerRename rename in renames)
        {
            if (string.Equals(rename.OldName, rename.NewName, StringComparison.Ordinal))
                continue;

            ObjectId oldId = LayerHelper.GetLayerId(tr, db, rename.OldName);

            if (oldId.IsNull || !used.TryGetValue(rename.Layer, out var layerIds) || !layerIds.Contains(oldId))
                continue;

            if (!LayerNameHelper.IsValid(rename.NewName))
                return OperationResult<IReadOnlyList<LayerRename>>.Fail($"\"{rename.NewName}\" is not a valid layer name.");

            ObjectId newId = LayerHelper.GetLayerId(tr, db, rename.NewName);

            if (!newId.IsNull && newId != oldId)
                return OperationResult<IReadOnlyList<LayerRename>>.Fail(
                    $"The layer \"{rename.NewName}\" already exists in the drawing; layer \"{rename.OldName}\" cannot be renamed to it.");

            toRename.Add((rename, oldId));
        }

        var renamedNames = toRename.Select(r => r.Rename.NewName).ToList();

        if (renamedNames.Count != renamedNames.Distinct(StringComparer.OrdinalIgnoreCase).Count())
            return OperationResult<IReadOnlyList<LayerRename>>.Fail("Two layers cannot be renamed to the same name.");

        foreach (var (rename, layerId) in toRename)
            LayerHelper.Rename(tr, db, layerId, rename.NewName);

        return OperationResult<IReadOnlyList<LayerRename>>.Ok(toRename.Select(r => r.Rename).ToList());
    }

    private static Dictionary<BuildingLayer, HashSet<ObjectId>> GetUsedLayerIds(Transaction tr, Database db, string protectorBlockName)
    {
        var protectorLayerIds = new HashSet<ObjectId>(
            BlockHelper.FindBlockReferences(tr, db, protectorBlockName)
                .Select(id => ((Entity)tr.GetObject(id, OpenMode.ForRead)).LayerId));

        return new Dictionary<BuildingLayer, HashSet<ObjectId>>
        {
            [BuildingLayer.ActiveProtectors] = protectorLayerIds,
            [BuildingLayer.InactiveProtectors] = protectorLayerIds,
            [BuildingLayer.ProtectionAreas] = ProtectionAreaFinder.GetLayerIds(tr, db, labels: false),
            [BuildingLayer.ProtectionAreaLabels] = ProtectionAreaFinder.GetLayerIds(tr, db, labels: true),
        };
    }
}
