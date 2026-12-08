using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Erases a lightning protector block reference and its protection areas; shared by the delete command and the UI window.</summary>
public static class LightningProtectorDelete
{
    /// <summary>
    /// Finds the protector block by its number, erases the protection areas it takes part in and then the reference
    /// itself; returns how many areas were removed. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<int> Delete(Transaction tr, Database db, int number)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<int>.Fail(found.Message, found.Exception);

        OperationResult<int> removed = ProtectionAreaBuildHelper.RemoveForProtector(tr, db, found.Result.Id, number);

        if (!removed.IsSuccess)
            return removed;

        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForWrite);
        br.Erase();

        return removed;
    }
}
