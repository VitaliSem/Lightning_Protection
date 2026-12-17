using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Models.Blocks;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcException = Autodesk.AutoCAD.Runtime.Exception;
// SetFocusToDwgView lives in AcMgd, referenced through the AutoCAD.NET package
using AcUtils = Autodesk.AutoCAD.Internal.Utils;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>
/// Lightning protectors of the active drawing for the UI window.
/// The window is modeless, so every access to the drawing takes the document lock.
/// </summary>
public class AcadLightningProtectorRepository : ILightningProtectorRepository
{
    private const string NoDrawingMessage = "No drawing is open.";
    private const string NoPointPickedMessage = "No position was picked on the drawing.";
    private const string NoProtectorPickedMessage = "No lightning protector was picked on the drawing.";
    private const string NoProtectorsSelectedMessage = "No lightning protectors were selected on the drawing.";

    public OperationResult<IReadOnlyList<LightningProtectorListEntry>> GetAll()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok([]);

        try
        {
            List<LightningProtectorReferenceDto> references;

            using (doc.LockDocument())
            using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
            {
                references = LightningProtectorFinder.FindAll(tr, doc.Database);
                tr.Commit();
            }

            var entries = new List<LightningProtectorListEntry>();

            foreach (LightningProtectorReferenceDto reference in references)
            {
                OperationResult<LightningProtectorBlockData> data = LightningProtectorBlockService.FromAttributeValues(reference.AttributeValues);

                if (!data.IsSuccess)
                    continue;

                entries.Add(new LightningProtectorListEntry(
                    data.Result,
                    new Point3D(reference.Position.X, reference.Position.Y, reference.Position.Z),
                    reference.LayoutName));
            }

            return OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(
                entries.OrderBy(e => e.Data.Number).ToList());
        }
        catch (AcException ex)
        {
            return OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail(
                $"AutoCAD error while reading lightning protectors: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Fail(
                "Error while reading lightning protectors: " + ex.Message, ex);
        }
    }

    public OperationResult<string> Focus(int number)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            OperationResult<string> focused;

            using (doc.LockDocument())
                focused = LightningProtectorFocus.Focus(doc, number);

            if (focused.IsSuccess)
                AcUtils.SetFocusToDwgView();

            return focused;
        }
        catch (AcException ex)
        {
            return OperationResult<string>.Fail($"AutoCAD error: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<string>.Fail("Error: " + ex.Message, ex);
        }
    }

    public OperationResult<LightningProtectorBlockData> Insert(LightningProtectorInsertDto dto)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<LightningProtectorBlockData>.Fail(NoDrawingMessage);

        try
        {
            var result = DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorInsert.Insert(tr, doc.Database, dto));

            if (result is { IsSuccess: true, Message: not null })
                doc.Editor.WriteMessage("\n" + result.Message);

            return result;
        }
        catch (AcException ex)
        {
            return OperationResult<LightningProtectorBlockData>.Fail(
                $"AutoCAD error while inserting the lightning protector: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<LightningProtectorBlockData>.Fail(
                "Error while inserting the lightning protector: " + ex.Message, ex);
        }
    }

    public OperationResult<IReadOnlyList<int>> InsertRepeatedly(LightningProtectorCatalogInsertDto dto)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<IReadOnlyList<int>>.Fail(NoDrawingMessage);

        var check = LightningProtectorBlockService.Create(new LightningProtectorBlockCreateDto
        {
            ExistingNumbers = [],
            Title = dto.Title,
            Type = dto.Type,
            HeightM = dto.HeightM,
            Description = dto.Description,
        });

        if (!check.IsSuccess)
            return OperationResult<IReadOnlyList<int>>.Fail(check.Message, check.Exception);

        var inserted = new List<int>();

        try
        {
            AcUtils.SetFocusToDwgView();

            while (true)
            {
                Point3d point;
                string name;
                double? baseHeight;

                using (doc.LockDocument())
                {
                    if (!PromptHelper.TryGetPoint(doc.Editor, PromptConstants.LightningProtectors.CatalogInsertionPoint, out point)
                        || !PromptHelper.TryGetString(doc.Editor, LightningProtectorPrompts.Name, out name)
                        || !PromptHelper.TryGetOptionalDouble(doc.Editor, PromptConstants.LightningProtectors.BaseHeight, out baseHeight))
                        return OperationResult<IReadOnlyList<int>>.Ok(inserted);
                }

                var insertDto = new LightningProtectorInsertDto
                {
                    Position = new Point3D(point.X, point.Y, point.Z),
                    Name = name,
                    Title = dto.Title,
                    Type = dto.Type,
                    HeightM = dto.HeightM,
                    BaseHeightM = baseHeight,
                    Description = dto.Description,
                    DbIdentifier = dto.DbIdentifier,
                };

                var result = DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorInsert.Insert(tr, doc.Database, insertDto));

                if (!result.IsSuccess)
                    return OperationResult<IReadOnlyList<int>>.Fail(WithInsertedCount(result.Message, inserted.Count), result.Exception);

                inserted.Add(result.Result.Number);

                if (result.Message is not null)
                    doc.Editor.WriteMessage("\n" + result.Message);

                doc.Editor.WriteMessage(string.Format(PromptConstants.LightningProtectors.Inserted, result.Result.Number));
            }
        }
        catch (AcException ex)
        {
            return OperationResult<IReadOnlyList<int>>.Fail(WithInsertedCount(
                $"AutoCAD error while inserting the lightning protector: {ex.ErrorStatus} - {ex.Message}", inserted.Count), ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<IReadOnlyList<int>>.Fail(WithInsertedCount(
                "Error while inserting the lightning protector: " + ex.Message, inserted.Count), ex);
        }
    }

    private static string WithInsertedCount(string message, int count) =>
        count == 0 ? message : $"{message} Lightning protectors inserted before the error: {count}.";

    public OperationResult<LightningProtectorUpdateResult> Update(int number, LightningProtectorBlockUpdateDto dto, bool removeProtectionAreas)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<LightningProtectorUpdateResult>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorUpdate.Update(tr, doc.Database, number, dto, removeProtectionAreas));
        }
        catch (AcException ex)
        {
            return OperationResult<LightningProtectorUpdateResult>.Fail(
                $"AutoCAD error while updating the lightning protector: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<LightningProtectorUpdateResult>.Fail(
                "Error while updating the lightning protector: " + ex.Message, ex);
        }
    }

    public OperationResult<bool> Link(int number, Guid recordId)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<bool>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorRecordLink.Link(tr, doc.Database, number, recordId));
        }
        catch (AcException ex)
        {
            return OperationResult<bool>.Fail(
                $"AutoCAD error while linking the lightning protector to its database record: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<bool>.Fail(
                "Error while linking the lightning protector to its database record: " + ex.Message, ex);
        }
    }

    public OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecord(LightningProtectorRecord record, int exceptNumber,
        bool removeProtectionAreas)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<LightningProtectorRecordSyncResult>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr =>
                LightningProtectorRecordLink.UpdateFromRecord(tr, doc.Database, record, exceptNumber, removeProtectionAreas));
        }
        catch (AcException ex)
        {
            return OperationResult<LightningProtectorRecordSyncResult>.Fail(
                $"AutoCAD error while updating the lightning protectors of the database record: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<LightningProtectorRecordSyncResult>.Fail(
                "Error while updating the lightning protectors of the database record: " + ex.Message, ex);
        }
    }

    public OperationResult<int> Delete(int number)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorDelete.Delete(tr, doc.Database, number));
        }
        catch (AcException ex)
        {
            return OperationResult<int>.Fail(
                $"AutoCAD error while deleting the lightning protector: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<int>.Fail(
                "Error while deleting the lightning protector: " + ex.Message, ex);
        }
    }

    public OperationResult<bool> ToggleActive(int number)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<bool>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => LightningProtectorToggleActive.Toggle(tr, doc.Database, number));
        }
        catch (AcException ex)
        {
            return OperationResult<bool>.Fail(
                $"AutoCAD error while switching the status of the lightning protector: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<bool>.Fail(
                "Error while switching the status of the lightning protector: " + ex.Message, ex);
        }
    }

    public OperationResult<Point3D> PickPosition()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<Point3D>.Fail(NoDrawingMessage);

        try
        {
            AcUtils.SetFocusToDwgView();

            using (doc.LockDocument())
            {
                if (!PromptHelper.TryGetPoint(doc.Editor, PromptConstants.LightningProtectors.InsertionPoint, out Point3d point))
                    return OperationResult<Point3D>.Fail(NoPointPickedMessage);

                return OperationResult<Point3D>.Ok(new Point3D(point.X, point.Y, point.Z));
            }
        }
        catch (AcException ex)
        {
            return OperationResult<Point3D>.Fail($"AutoCAD error: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<Point3D>.Fail("Error: " + ex.Message, ex);
        }
    }

    public OperationResult<int> PickProtector()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            AcUtils.SetFocusToDwgView();

            ObjectId id;

            using (doc.LockDocument())
            {
                if (!PromptHelper.TryGetBlockReference(doc.Editor, PromptConstants.LightningProtectors.Select,
                        PromptConstants.LightningProtectors.SelectRejected, out id))
                    return OperationResult<int>.Fail(NoProtectorPickedMessage);
            }

            return DocumentHelper.ReadDrawing(doc, tr => LightningProtectorFinder.GetNumber(tr, doc.Database, id));
        }
        catch (AcException ex)
        {
            return OperationResult<int>.Fail($"AutoCAD error: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<int>.Fail("Error: " + ex.Message, ex);
        }
    }

    public OperationResult<List<int>> PickProtectors()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<List<int>>.Fail(NoDrawingMessage);

        try
        {
            AcUtils.SetFocusToDwgView();

            List<ObjectId> ids;

            using (doc.LockDocument())
            {
                if (!PromptHelper.TryGetBlockReferences(doc.Editor, PromptConstants.LightningProtectors.SelectSeveral, out ids))
                    return OperationResult<List<int>>.Fail(NoProtectorsSelectedMessage);
            }

            var numbers = DocumentHelper.ReadDrawing(doc, tr => LightningProtectorFinder.GetNumbers(tr, doc.Database, ids));

            return numbers.Count > 0
                ? OperationResult<List<int>>.Ok(numbers)
                : OperationResult<List<int>>.Fail(NoProtectorsSelectedMessage);
        }
        catch (AcException ex)
        {
            return OperationResult<List<int>>.Fail($"AutoCAD error: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (System.Exception ex)
        {
            return OperationResult<List<int>>.Fail("Error: " + ex.Message, ex);
        }
    }
}
