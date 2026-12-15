using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Link of lightning protector blocks to their database record; used by the UI window only.</summary>
public static class LightningProtectorRecordLink
{
    private static readonly string[] RecordTags =
    [
        LightningProtectorAttributes.Title,
        LightningProtectorAttributes.Type,
        LightningProtectorAttributes.HeightM,
        LightningProtectorAttributes.Description,
    ];

    /// <summary>
    /// Writes the database record id to the protector block with the given number; a block whose definition has no
    /// such attribute is left unchanged. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<bool> Link(Transaction tr, Database db, int number, Guid recordId)
    {
        var found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<bool>.Fail(found.Message, found.Exception);

        var br = (BlockReference)tr.GetObject(found.Result.Id, OpenMode.ForRead);

        BlockAttributeHelper.SetAttributeValues(tr, br, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { LightningProtectorAttributes.DbIdentifier, recordId.ToString() },
        });

        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// Writes the values of the database record to every other protector block linked to it, keeping the values of
    /// the protector itself, and on request erases the protection areas those protectors take part in.
    /// The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecord(Transaction tr, Database db,
        LightningProtectorRecord record, int exceptNumber, bool removeProtectionAreas)
    {
        var result = new LightningProtectorRecordSyncResult();

        foreach (var reference in LightningProtectorFinder.FindAll(tr, db))
        {
            var current = LightningProtectorBlockService.FromAttributeValues(reference.AttributeValues);

            if (!current.IsSuccess || current.Result.Number == exceptNumber
                || !LightningProtectorBlockService.IsLinkedTo(current.Result, record.Id))
                continue;

            var updated = LightningProtectorBlockService.ApplyRecord(current.Result, record);

            if (!updated.IsSuccess)
                return OperationResult<LightningProtectorRecordSyncResult>.Fail(updated.Message, updated.Exception);

            if (removeProtectionAreas)
            {
                var removed = ProtectionAreaBuildHelper.RemoveForProtector(tr, db, reference.Id, current.Result.Number);

                if (!removed.IsSuccess)
                    return OperationResult<LightningProtectorRecordSyncResult>.Fail(removed.Message, removed.Exception);

                result.DeletedAreaCount += removed.Result;
            }

            var newValues = LightningProtectorBlockService.ToAttributeValues(updated.Result);
            var br = (BlockReference)tr.GetObject(reference.Id, OpenMode.ForRead);

            BlockAttributeHelper.SetAttributeValues(tr, br,
                RecordTags.ToDictionary(tag => tag, tag => newValues[tag], StringComparer.OrdinalIgnoreCase));

            result.UpdatedCount++;
        }

        return OperationResult<LightningProtectorRecordSyncResult>.Ok(result);
    }
}
