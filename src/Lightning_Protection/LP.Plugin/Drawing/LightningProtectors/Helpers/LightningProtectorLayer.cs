using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Acad;
using LP.Plugin.Models;

namespace LP.Plugin.Drawing.LightningProtectors.Helpers;

/// <summary>The layers of lightning protector references: one for the active protectors and one for the inactive ones.</summary>
public static class LightningProtectorLayer
{
    private const short ActiveColorIndex = 5;
    private const short InactiveColorIndex = 8;

    /// <summary>Returns the layer for protectors of the given status, creating it when missing; fails when it is locked.</summary>
    public static OperationResult<ObjectId> Ensure(Transaction tr, Database db, ApplicationSettings settings, bool isActive)
    {
        ObjectId layerId = LayerHelper.EnsureLayer(tr, db, isActive
            ? new LayerDto { Name = settings.ActiveProtectorsLayer, ColorIndex = ActiveColorIndex, Description = "Lightning protectors" }
            : new LayerDto { Name = settings.InactiveProtectorsLayer, ColorIndex = InactiveColorIndex, Description = "Inactive lightning protectors" });

        if (LayerHelper.IsLocked(tr, layerId))
            return OperationResult<ObjectId>.Fail(
                $"Layer {(isActive ? settings.ActiveProtectorsLayer : settings.InactiveProtectorsLayer)} is locked; unlock it to place the lightning protector on it.");

        return OperationResult<ObjectId>.Ok(layerId);
    }

    /// <summary>
    /// Moves a protector reference, with its attributes, to the layer of its active status; fails when that layer
    /// or the layer it is on is locked.
    /// </summary>
    public static OperationResult<bool> Apply(Transaction tr, BlockReference br, ApplicationSettings settings, bool isActive)
    {
        OperationResult<ObjectId> layer = Ensure(tr, br.Database, settings, isActive);

        if (!layer.IsSuccess)
            return OperationResult<bool>.Fail(layer.Message, layer.Exception);

        if (br.LayerId == layer.Result)
            return OperationResult<bool>.Ok(isActive);

        if (LayerHelper.IsLocked(tr, br.LayerId))
            return OperationResult<bool>.Fail($"Layer {br.Layer} is locked; unlock it to move the lightning protector.");

        LayerHelper.MoveToLayer(br, layer.Result);
        BlockAttributeHelper.MoveAttributesToLayer(tr, br, layer.Result);

        return OperationResult<bool>.Ok(isActive);
    }
}
