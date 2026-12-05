using System.Globalization;
using Autodesk.AutoCAD.ApplicationServices;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Models.ProtectionAreas;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcException = Autodesk.AutoCAD.Runtime.Exception;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Protection areas of the active drawing for the UI window.
/// The window is modeless, so every access to the drawing takes the document lock.
/// </summary>
public class AcadProtectionAreaRepository : IProtectionAreaRepository
{
    private const string NoDrawingMessage = "No drawing is open.";

    public OperationResult<int> CountSingleRodAreas(int number)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            var existing = DocumentHelper.ReadDrawing(doc, tr => SingleRodProtectionAreaBuild.FindExisting(tr, doc.Database, number));

            return existing.IsSuccess
                ? OperationResult<int>.Ok(existing.Result.Count)
                : OperationResult<int>.Fail(existing.Message);
        }
        catch (AcException ex)
        {
            return OperationResult<int>.Fail(
                $"AutoCAD error while reading protection areas: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<int>.Fail("Error while reading protection areas: " + ex.Message, ex);
        }
    }

    /// <summary>
    /// Builds the area through the same drawing code as the command, in one transaction. The outcome text names the
    /// replaced areas and adds the warning of the build, if any.
    /// </summary>
    public OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            var removedCount = 0;

            var built = DocumentHelper.ChangeDrawing(doc, tr =>
            {
                if (dto.RemoveExisting)
                {
                    var existing = SingleRodProtectionAreaBuild.FindExisting(tr, doc.Database, dto.Number);
                    removedCount = existing.IsSuccess ? existing.Result.Count : 0;
                }

                return SingleRodProtectionAreaBuild.Build(tr, doc.Database, new SingleRodProtectionAreaDto
                {
                    Number = dto.Number,
                    HxM = dto.HxM,
                    Reliability = dto.Reliability,
                    Method = dto.Method,
                    RemoveExisting = dto.RemoveExisting,
                });
            });

            if (!built.IsSuccess)
                return OperationResult<string>.Fail(built.Message, built.Exception);

            var method = CalculationMethodOption.All.First(o => o.Method == dto.Method);
            var lines = new List<string>();

            if (removedCount > 0)
                lines.Add(string.Format(CultureInfo.InvariantCulture, ProtectionAreaPrompts.Removed, removedCount, dto.Number).Trim());

            lines.Add(ProtectionAreaPrompts.FormatBuiltInWindow(dto.Number, dto.HxM, dto.Reliability, method));

            if (!string.IsNullOrEmpty(built.Message))
                lines.Add(built.Message.Trim());

            return OperationResult<string>.Ok(string.Join("\n", lines));
        }
        catch (AcException ex)
        {
            return OperationResult<string>.Fail(
                $"AutoCAD error while building the protection area: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Fail("Error while building the protection area: " + ex.Message, ex);
        }
    }
}
