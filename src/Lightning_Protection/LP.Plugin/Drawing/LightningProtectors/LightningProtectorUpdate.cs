using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Settings;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Changes the attributes of an existing lightning protector block; shared by the edit command and the UI window.</summary>
public static class LightningProtectorUpdate
{
    /// <summary>
    /// Finds the protector block by its number, validates the new data against its current one and writes
    /// the editable attributes, moving the block to the layer of its active status; the placement of the block is
    /// untouched. On request also erases the protection areas
    /// the protector takes part in. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<LightningProtectorUpdateResult> Update(Transaction tr, Database db, int number,
        LightningProtectorBlockUpdateDto dto, bool removeProtectionAreas)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<LightningProtectorUpdateResult>.Fail(found.Message, found.Exception);

        OperationResult<LightningProtectorBlockData> current = LightningProtectorBlockService.FromAttributeValues(found.Result.AttributeValues);

        if (!current.IsSuccess)
            return OperationResult<LightningProtectorUpdateResult>.Fail(current.Message, current.Exception);

        OperationResult<LightningProtectorBlockData> result = LightningProtectorBlockService.Update(current.Result, dto);

        if (!result.IsSuccess)
            return OperationResult<LightningProtectorUpdateResult>.Fail(result.Message, result.Exception);

        var removedAreaCount = 0;

        if (removeProtectionAreas)
        {
            OperationResult<int> removed = ProtectionAreaBuildHelper.RemoveForProtector(tr, db, found.Result.Id, number);

            if (!removed.IsSuccess)
                return OperationResult<LightningProtectorUpdateResult>.Fail(removed.Message, removed.Exception);

            removedAreaCount = removed.Result;
        }

        IDictionary<string, string> newValues = LightningProtectorBlockService.ToAttributeValues(result.Result);
        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForRead);

        OperationResult<bool> moved = LightningProtectorLayer.Apply(tr, br, PluginSettings.Load(), result.Result.IsActive);

        if (!moved.IsSuccess)
            return OperationResult<LightningProtectorUpdateResult>.Fail(moved.Message, moved.Exception);

        BlockAttributeHelper.SetAttributeValues(tr, br, LightningProtectorAttributes.EditableTags
            .ToDictionary(tag => tag, tag => newValues[tag], StringComparer.OrdinalIgnoreCase));

        return OperationResult<LightningProtectorUpdateResult>.Ok(
            new LightningProtectorUpdateResult { Data = result.Result, DeletedAreaCount = removedAreaCount }, result.Message);
    }
}
