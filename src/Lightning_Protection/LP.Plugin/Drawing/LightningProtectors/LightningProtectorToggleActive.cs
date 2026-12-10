using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Settings;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Switches the active status of a lightning protector block; shared by the toggle command and the UI window.</summary>
public static class LightningProtectorToggleActive
{
    /// <summary>
    /// Finds the protector block by its number, writes the opposite of its stored active status and moves the block
    /// to the layer of that status; nothing else changes. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<bool> Toggle(Transaction tr, Database db, int number)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<bool>.Fail(found.Message, found.Exception);

        OperationResult<bool> toggled = LightningProtectorBlockService.ToggleActive(found.Result.AttributeValues);

        if (!toggled.IsSuccess)
            return toggled;

        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForRead);

        OperationResult<bool> moved = LightningProtectorLayer.Apply(tr, br, PluginSettings.Load(), toggled.Result);

        if (!moved.IsSuccess)
            return moved;

        BlockAttributeHelper.SetAttributeValues(tr, br, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { LightningProtectorAttributes.IsActive, LightningProtectorBlockService.FormatIsActive(toggled.Result) },
        });

        return toggled;
    }
}
