using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Acad;
using LP.Plugin.Settings;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcException = Autodesk.AutoCAD.Runtime.Exception;

namespace LP.Plugin.Drawing.Settings;

/// <summary>
/// Settings of the active drawing for the UI window, read from and written to the drawing itself.
/// Annotation scales are object contexts and need no transaction, but the modeless window still takes the document lock.
/// </summary>
public class AcadDrawingSettingsRepository : IDrawingSettingsRepository
{
    private const string NoDrawingMessage = "No drawing is open.";
    private const string UnitlessName = "Unitless";

    public OperationResult<string> GetDrawingName()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        return doc is null
            ? OperationResult<string>.Fail(NoDrawingMessage)
            : OperationResult<string>.Ok(System.IO.Path.GetFileName(doc.Name));
    }

    public OperationResult<DrawingScaleList> GetScales()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<DrawingScaleList>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
            {
                Database db = doc.Database;

                return OperationResult<DrawingScaleList>.Ok(new DrawingScaleList
                {
                    Names = ScaleHelper.GetAllScales(db).Select(s => s.Name).ToList(),
                    Current = db.Cannoscale.Name,
                });
            }
        }
        catch (AcException ex)
        {
            return OperationResult<DrawingScaleList>.Fail(
                $"AutoCAD error while reading the drawing scales: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<DrawingScaleList>.Fail("Error while reading the drawing scales: " + ex.Message, ex);
        }
    }

    public OperationResult<string> SetCurrentScale(string name)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
            {
                if (!ScaleHelper.SetCurrentScale(doc.Database, name))
                    return OperationResult<string>.Fail($"The drawing has no scale \"{name}\".");

                doc.Editor.Regen();
                doc.Editor.UpdateScreen();

                return OperationResult<string>.Ok(doc.Database.Cannoscale.Name);
            }
        }
        catch (AcException ex)
        {
            return OperationResult<string>.Fail(
                $"AutoCAD error while setting the drawing scale: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Fail("Error while setting the drawing scale: " + ex.Message, ex);
        }
    }

    public OperationResult<DrawingUnits> GetUnits()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<DrawingUnits>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
            {
                UnitsValue units = doc.Database.Insunits;

                return OperationResult<DrawingUnits>.Ok(new DrawingUnits
                {
                    Current = UnitsHelper.GetUnitCode(units),
                    Name = units == UnitsValue.Undefined ? UnitlessName : units.ToString(),
                });
            }
        }
        catch (AcException ex)
        {
            return OperationResult<DrawingUnits>.Fail(
                $"AutoCAD error while reading the drawing units: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<DrawingUnits>.Fail("Error while reading the drawing units: " + ex.Message, ex);
        }
    }

    public OperationResult<string> SetUnits(string code)
    {
        if (!UnitsHelper.TryGetUnitsValue(code, out var units))
            return OperationResult<string>.Fail($"The drawing units \"{code}\" are not supported.");

        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
            {
                doc.Database.Insunits = units;

                return OperationResult<string>.Ok(UnitsHelper.GetUnitCode(doc.Database.Insunits) ?? code);
            }
        }
        catch (AcException ex)
        {
            return OperationResult<string>.Fail(
                $"AutoCAD error while setting the drawing units: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Fail("Error while setting the drawing units: " + ex.Message, ex);
        }
    }

    public OperationResult<int> GetPrecision()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
                return OperationResult<int>.Ok(doc.Database.Luprec);
        }
        catch (AcException ex)
        {
            return OperationResult<int>.Fail(
                $"AutoCAD error while reading the drawing precision: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<int>.Fail("Error while reading the drawing precision: " + ex.Message, ex);
        }
    }

    public OperationResult<int> SetPrecision(int precision)
    {
        if (!DrawingPrecision.IsSupported(precision))
            return OperationResult<int>.Fail(
                $"The drawing precision {precision} is not supported, use {DrawingPrecision.Min} to {DrawingPrecision.Max}.");

        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            using (doc.LockDocument())
            {
                doc.Database.Luprec = precision;

                return OperationResult<int>.Ok(doc.Database.Luprec);
            }
        }
        catch (AcException ex)
        {
            return OperationResult<int>.Fail(
                $"AutoCAD error while setting the drawing precision: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<int>.Fail("Error while setting the drawing precision: " + ex.Message, ex);
        }
    }

    public OperationResult<DrawingTextStyleList> GetTextStyles()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<DrawingTextStyleList>.Fail(NoDrawingMessage);

        try
        {
            return OperationResult<DrawingTextStyleList>.Ok(DocumentHelper.ReadDrawing(doc, tr => new DrawingTextStyleList
            {
                Styles = TextStyleHelper.GetTextStyles(tr, doc.Database),
                Current = TextStyleHelper.GetName(tr, doc.Database.Textstyle),
            }));
        }
        catch (AcException ex)
        {
            return OperationResult<DrawingTextStyleList>.Fail(
                $"AutoCAD error while reading the drawing text styles: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<DrawingTextStyleList>.Fail("Error while reading the drawing text styles: " + ex.Message, ex);
        }
    }

    public OperationResult<string> SetTextStyle(string name)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            OperationResult<string> applied = DocumentHelper.ChangeDrawing(doc,
                tr => DrawingTextStyleApply.Apply(tr, doc.Database, name, PluginSettings.Load().ProtectorBlockName));

            if (applied.IsSuccess)
            {
                using (doc.LockDocument())
                    doc.Editor.Regen();
            }

            return applied;
        }
        catch (AcException ex)
        {
            return OperationResult<string>.Fail(
                $"AutoCAD error while setting the drawing text style: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Fail("Error while setting the drawing text style: " + ex.Message, ex);
        }
    }

    public OperationResult<IReadOnlyList<LayerRename>> RenameLayers(IReadOnlyList<LayerRename> renames)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null || renames.Count == 0)
            return OperationResult<IReadOnlyList<LayerRename>>.Ok([]);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => BuildingLayerRename.Rename(tr, doc.Database, renames, PluginSettings.Load().ProtectorBlockName));
        }
        catch (AcException ex)
        {
            return OperationResult<IReadOnlyList<LayerRename>>.Fail(
                $"AutoCAD error while renaming the drawing layers: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<IReadOnlyList<LayerRename>>.Fail("Error while renaming the drawing layers: " + ex.Message, ex);
        }
    }

    public OperationResult<IReadOnlyList<BlockDefinitionInfo>> GetBlockDefinitions(string drawingPath)
    {
        OperationResult<Database> opened = SideDatabaseHelper.Open(drawingPath);

        if (!opened.IsSuccess)
            return OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Fail(opened.Message, opened.Exception);

        try
        {
            using Database db = opened.Result;
            using Transaction tr = db.TransactionManager.StartTransaction();

            List<BlockDefinitionInfo> definitions = BlockHelper.GetDefinitions(tr, db);

            tr.Commit();

            return OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Ok(definitions);
        }
        catch (AcException ex)
        {
            return OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Fail(
                $"AutoCAD error while reading the blocks of \"{drawingPath}\": {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Fail(
                $"Error while reading the blocks of \"{drawingPath}\": {ex.Message}", ex);
        }
    }

    public OperationResult<bool> ChangeProtectorBlock(ProtectorBlockChange change)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null || change.IsEmpty)
            return OperationResult<bool>.Ok(false);

        try
        {
            return DocumentHelper.ChangeDrawing(doc, tr => ProtectorBlockChangeApply.Apply(tr, doc.Database, change));
        }
        catch (AcException ex)
        {
            return OperationResult<bool>.Fail(
                $"AutoCAD error while changing the protector block: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<bool>.Fail("Error while changing the protector block: " + ex.Message, ex);
        }
    }
}
