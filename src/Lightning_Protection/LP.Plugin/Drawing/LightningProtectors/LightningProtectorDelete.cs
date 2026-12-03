using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Erases a lightning protector block reference; shared by the delete command and the UI window.</summary>
public static class LightningProtectorDelete
{
    /// <summary>
    /// Finds the protector block by its number and erases that reference only; its attributes are not validated,
    /// so a protector with invalid values can still be deleted. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<int> Delete(Transaction tr, Database db, int number)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<int>.Fail(found.Message, found.Exception);

        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForWrite);
        br.Erase();

        return OperationResult<int>.Ok(number);
    }
}
