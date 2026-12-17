using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.Blocks;
// Core.Application (AcCoreMgd) exists in both targets; the full Application (AcMgd) is not referenced on net8.0
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcException = Autodesk.AutoCAD.Runtime.Exception;

[assembly: CommandClass(typeof(LP.Plugin.Commands.LightningProtectorCommands))]

namespace LP.Plugin.Commands;

public class LightningProtectorCommands
{
    [CommandMethod(CommandNames.LightningProtector.Insert)]
    public void InsertLightningProtector()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetPoint(ed, PromptConstants.LightningProtectors.InsertionPoint, out Point3d position)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.Name, out var name)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.Title, out var title)) return;
            if (!PromptHelper.TryGetKeyword(ed, LightningProtectorPrompts.TypeChoice, out var typeKeyword)) return;
            if (!PromptHelper.TryGetDouble(ed, LightningProtectorPrompts.Height, out var height)) return;
            if (!PromptHelper.TryGetOptionalDouble(ed, PromptConstants.LightningProtectors.BaseHeight, out var baseHeight)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.Description, out var description)) return;

            using Transaction tr = db.TransactionManager.StartTransaction();

            OperationResult<LightningProtectorBlockData> result = LightningProtectorInsert.Insert(tr, db,
                new LightningProtectorInsertDto
                {
                    Position = new Point3D(position.X, position.Y, position.Z),
                    Name = name,
                    Title = title,
                    Type = LightningProtectorPrompts.TypeFromKeyword(typeKeyword),
                    HeightM = height,
                    BaseHeightM = baseHeight,
                    Description = description,
                });

            if (!result.IsSuccess)
            {
                ed.WriteMessage("\n" + result.Message);
                return;
            }

            tr.Commit();

            if (result.Message is not null)
                ed.WriteMessage("\n" + result.Message);

            ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.Inserted, result.Result.Number));
        }
        catch (AcException ex)
        {
            ed.WriteMessage($"\nAutoCAD error: {ex.ErrorStatus} - {ex.Message}");
        }
        catch (System.Exception ex)
        {
            ed.WriteMessage("\nError: " + ex.Message);
        }
    }

    [CommandMethod(CommandNames.LightningProtector.Edit)]
    public void EditLightningProtector()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetPositiveInt(ed, PromptConstants.LightningProtectors.Number, out var number)) return;

            OperationResult<LightningProtectorReferenceDto> found;
            var areaCount = 0;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                found = LightningProtectorFinder.FindByNumber(tr, db, number);

                if (found.IsSuccess)
                    areaCount = ProtectionAreaFinder.CountForProtector(tr, db, found.Result.Id);

                tr.Commit();
            }

            if (!found.IsSuccess)
            {
                ed.WriteMessage("\n" + found.Message);
                return;
            }

            OperationResult<LightningProtectorBlockData> current =
                LightningProtectorBlockService.FromAttributeValues(found.Result.AttributeValues);

            if (!current.IsSuccess)
            {
                ed.WriteMessage("\n" + current.Message);
                return;
            }

            LightningProtectorBlockData data = current.Result;

            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.EditName(data.Name), out var name)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.EditTitle(data.Title), out var title)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.EditType(data.Type), out var type)) return;
            if (!PromptHelper.TryGetDouble(ed, LightningProtectorPrompts.EditHeight(data.HeightM), out var height)) return;
            if (!PromptHelper.TryGetClearableDouble(ed, LightningProtectorPrompts.EditBaseHeight(data.BaseHeightM), out var baseHeight)) return;
            if (!PromptHelper.TryGetString(ed, LightningProtectorPrompts.EditDescription(data.Description), out var description)) return;
            if (!PromptHelper.TryGetKeyword(ed, LightningProtectorPrompts.IsActive(data.IsActive), out var isActiveKeyword)) return;

            var isActive = CommonPrompts.IsYes(isActiveKeyword);
            var removeAreas = false;

            if (areaCount > 0)
            {
                if (!PromptHelper.TryGetKeyword(ed, LightningProtectorPrompts.ConfirmRemoveAreas(number, areaCount), out var removeKeyword)) return;

                removeAreas = CommonPrompts.IsYes(removeKeyword);
            }

            int removedAreaCount;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                OperationResult<LightningProtectorUpdateResult> result = LightningProtectorUpdate.Update(tr, db, number,
                    new LightningProtectorBlockUpdateDto
                    {
                        Name = name,
                        Title = title,
                        Type = type,
                        HeightM = height,
                        BaseHeightM = baseHeight,
                        Description = description,
                        IsActive = isActive,
                    }, removeAreas);

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
                removedAreaCount = result.Result.DeletedAreaCount;
            }

            ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.Updated, number));

            if (removedAreaCount > 0)
                ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.AreasDeleted, removedAreaCount));
        }
        catch (AcException ex)
        {
            ed.WriteMessage($"\nAutoCAD error: {ex.ErrorStatus} - {ex.Message}");
        }
        catch (System.Exception ex)
        {
            ed.WriteMessage("\nError: " + ex.Message);
        }
    }

    [CommandMethod(CommandNames.LightningProtector.ToggleActive)]
    public void ToggleLightningProtectorActive()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetPositiveInt(ed, PromptConstants.LightningProtectors.Number, out var number)) return;

            using Transaction tr = db.TransactionManager.StartTransaction();

            OperationResult<bool> toggled = LightningProtectorToggleActive.Toggle(tr, db, number);

            if (!toggled.IsSuccess)
            {
                ed.WriteMessage("\n" + toggled.Message);
                return;
            }

            tr.Commit();
            ed.WriteMessage(string.Format(toggled.Result ? PromptConstants.LightningProtectors.Activated : PromptConstants.LightningProtectors.Deactivated, number));
        }
        catch (AcException ex)
        {
            ed.WriteMessage($"\nAutoCAD error: {ex.ErrorStatus} - {ex.Message}");
        }
        catch (System.Exception ex)
        {
            ed.WriteMessage("\nError: " + ex.Message);
        }
    }

    [CommandMethod(CommandNames.LightningProtector.Delete)]
    public void DeleteLightningProtector()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetPositiveInt(ed, PromptConstants.LightningProtectors.Number, out var number)) return;

            OperationResult<LightningProtectorReferenceDto> found;
            var areaCount = 0;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                found = LightningProtectorFinder.FindByNumber(tr, db, number);

                if (found.IsSuccess)
                    areaCount = ProtectionAreaFinder.CountForProtector(tr, db, found.Result.Id);

                tr.Commit();
            }

            if (!found.IsSuccess)
            {
                ed.WriteMessage("\n" + found.Message);
                return;
            }

            found.Result.AttributeValues.TryGetValue(LightningProtectorAttributes.Name, out var name);

            if (!PromptHelper.TryGetKeyword(ed, LightningProtectorPrompts.ConfirmDelete(number, name ?? "", areaCount), out var confirmKeyword)
                || !CommonPrompts.IsYes(confirmKeyword))
            {
                ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.DeleteCancelled, number));
                return;
            }

            int removedAreaCount;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                OperationResult<int> result = LightningProtectorDelete.Delete(tr, db, number);

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
                removedAreaCount = result.Result;
            }

            ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.Deleted, number));

            if (removedAreaCount > 0)
                ed.WriteMessage(string.Format(PromptConstants.LightningProtectors.AreasDeleted, removedAreaCount));
        }
        catch (AcException ex)
        {
            ed.WriteMessage($"\nAutoCAD error: {ex.ErrorStatus} - {ex.Message}");
        }
        catch (System.Exception ex)
        {
            ed.WriteMessage("\nError: " + ex.Message);
        }
    }

    [CommandMethod(CommandNames.LightningProtector.Focus, CommandFlags.Redraw)]
    public void FocusLightningProtector()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetPositiveInt(ed, PromptConstants.LightningProtectors.Number, out var number)) return;

            OperationResult<string> focused = LightningProtectorFocus.Focus(doc, number);

            ed.WriteMessage("\n" + focused.Message);
        }
        catch (AcException ex)
        {
            ed.WriteMessage($"\nAutoCAD error: {ex.ErrorStatus} - {ex.Message}");
        }
        catch (System.Exception ex)
        {
            ed.WriteMessage("\nError: " + ex.Message);
        }
    }
}
