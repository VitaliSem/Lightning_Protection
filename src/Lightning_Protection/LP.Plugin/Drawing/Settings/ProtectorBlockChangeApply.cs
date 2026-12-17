using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors;

namespace LP.Plugin.Drawing.Settings;

/// <summary>Brings the drawing's protector block definition in line with a change of its name or look in the settings.</summary>
public static class ProtectorBlockChangeApply
{
    /// <summary>Renames the drawing's protector block definition and replaces its look; the caller commits on success.</summary>
    public static OperationResult<bool> Apply(Transaction tr, Database db, ProtectorBlockChange change)
    {
        ObjectId definitionId = BlockHelper.GetBlockId(tr, db, change.OldName);

        if (definitionId.IsNull)
            return OperationResult<bool>.Ok(false);

        if (change.ChangesName)
        {
            if (!BlockNameHelper.IsValid(change.NewName))
                return OperationResult<bool>.Fail($"\"{change.NewName}\" is not a valid block name.");

            ObjectId takenId = BlockHelper.GetBlockId(tr, db, change.NewName);

            if (!takenId.IsNull && takenId != definitionId)
                return OperationResult<bool>.Fail(
                    $"The block \"{change.NewName}\" already exists in the drawing; the protector block \"{change.OldName}\" cannot be renamed to it.");

            BlockHelper.Rename(tr, db, definitionId, change.NewName);
        }

        if (!change.ChangesAppearance)
            return OperationResult<bool>.Ok(true);

        OperationResult<bool> replaced = LightningProtectorBlock.ReplaceAppearance(tr, db, definitionId, change.NewSource);

        if (!replaced.IsSuccess)
            return OperationResult<bool>.Fail($"The protector block could not be replaced: {replaced.Message}.", replaced.Exception);

        BlockAttributeHelper.SetTextStyle(tr, db, definitionId, db.Textstyle);

        return replaced;
    }
}
