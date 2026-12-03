using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Changes the attributes of an existing lightning protector block; shared by the edit command and the UI window.</summary>
public static class LightningProtectorUpdate
{
    /// <summary>
    /// Finds the protector block by its number, validates the new data against its current one and writes
    /// the editable attributes; the placement of the block is untouched. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<LightningProtectorBlockData> Update(Transaction tr, Database db, int number,
        LightningProtectorBlockUpdateDto dto)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<LightningProtectorBlockData>.Fail(found.Message, found.Exception);

        OperationResult<LightningProtectorBlockData> current = LightningProtectorBlockService.FromAttributeValues(found.Result.AttributeValues);

        if (!current.IsSuccess)
            return current;

        OperationResult<LightningProtectorBlockData> result = LightningProtectorBlockService.Update(current.Result, dto);

        if (!result.IsSuccess)
            return result;

        IDictionary<string, string> newValues = LightningProtectorBlockService.ToAttributeValues(result.Result);
        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForRead);

        BlockAttributeHelper.SetAttributeValues(tr, br, LightningProtectorAttributes.EditableTags
            .ToDictionary(tag => tag, tag => newValues[tag], StringComparer.OrdinalIgnoreCase));

        return result;
    }
}
