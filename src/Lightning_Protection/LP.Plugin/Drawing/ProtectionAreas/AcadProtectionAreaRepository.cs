using System.Globalization;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Constants;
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

    public OperationResult<int> CountSingleRodAreas(int number) =>
        CountAreas((tr, db) => SingleRodProtectionAreaBuild.FindExisting(tr, db, number));

    public OperationResult<int> CountDoubleRodAreas(int number1, int number2) =>
        CountAreas((tr, db) => DoubleRodProtectionAreaBuild.FindExisting(tr, db, number1, number2));

    public OperationResult<int> CountSingleWireAreas(int number1, int number2) =>
        CountAreas((tr, db) => SingleWireProtectionAreaBuild.FindExisting(tr, db, number1, number2));

    public OperationResult<int> CountCombinedAreas(IReadOnlyList<int> numbers) =>
        CountAreas((tr, db) => CombinedProtectionAreaBuild.FindExisting(tr, db, numbers));

    public OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto) =>
        BuildAreaWithText(dto.RemoveExisting,
            (tr, db) => SingleRodProtectionAreaBuild.FindExisting(tr, db, dto.Number),
            (tr, db) => SingleRodProtectionAreaBuild.Build(tr, db, new SingleRodProtectionAreaDto
            {
                Number = dto.Number,
                HxM = dto.HxM,
                Reliability = dto.Reliability,
                Method = dto.Method,
                RemoveExisting = dto.RemoveExisting,
            }),
            removedCount => string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.Removed, removedCount, dto.Number),
            ProtectionAreaPrompts.FormatBuiltInWindow(dto.Number, dto.HxM, dto.Reliability, GetMethod(dto.Method)));

    public OperationResult<string> BuildDoubleRod(DoubleRodProtectionAreaBuildDto dto)
    {
        var span = new ProtectionAreaSpanDto
        {
            Kind = ProtectionAreaKind.DoubleRod,
            Number1 = dto.Number1,
            Number2 = dto.Number2,
            HxM = dto.HxM,
            Reliability = dto.Reliability,
            Method = dto.Method,
            RemoveExisting = dto.RemoveExisting,
        };

        return BuildAreaWithText(span.RemoveExisting,
            (tr, db) => DoubleRodProtectionAreaBuild.FindExisting(tr, db, span.Number1, span.Number2),
            (tr, db) => DoubleRodProtectionAreaBuild.Build(tr, db, span),
            removedCount => string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.RemovedDoubleRod, removedCount,
                span.Number1, span.Number2),
            ProtectionAreaPrompts.FormatBuiltSpanInWindow(span, GetMethod(span.Method)));
    }

    public OperationResult<string> BuildSingleWire(SingleWireProtectionAreaBuildDto dto)
    {
        var span = new ProtectionAreaSpanDto
        {
            Kind = ProtectionAreaKind.SingleWire,
            Number1 = dto.Number1,
            Number2 = dto.Number2,
            HxM = dto.HxM,
            Reliability = dto.Reliability,
            Method = dto.Method,
            RemoveExisting = dto.RemoveExisting,
        };

        return BuildAreaWithText(span.RemoveExisting,
            (tr, db) => SingleWireProtectionAreaBuild.FindExisting(tr, db, span.Number1, span.Number2),
            (tr, db) => SingleWireProtectionAreaBuild.Build(tr, db, span),
            removedCount => string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.RemovedWire, removedCount,
                span.Number1, span.Number2),
            ProtectionAreaPrompts.FormatBuiltSpanInWindow(span, GetMethod(span.Method)));
    }

    public OperationResult<string> BuildCombined(CombinedProtectionAreaBuildDto dto)
    {
        var combined = new CombinedProtectionAreaDto
        {
            Numbers = dto.Numbers.ToList(),
            HxM = dto.HxM,
            Reliability = dto.Reliability,
            Method = dto.Method,
            RemoveExisting = dto.RemoveExisting,
        };

        return BuildAreaWithOutcome(combined.RemoveExisting,
            (tr, db) => CombinedProtectionAreaBuild.FindExisting(tr, db, combined.Numbers),
            (tr, db) => CombinedProtectionAreaBuild.Build(tr, db, combined),
            (built, removedCount) => ProtectionAreaPrompts.FormatCombinedOutcome(combined, built.Result, removedCount, GetMethod(combined.Method)));
    }

    public OperationResult<double> GetSpanLength(int number1, int number2)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<double>.Fail(NoDrawingMessage);

        try
        {
            return DocumentHelper.ReadDrawing(doc, tr => SingleWireProtectionAreaBuild.GetSpanLength(tr, doc.Database, number1, number2));
        }
        catch (AcException ex)
        {
            return OperationResult<double>.Fail(
                $"AutoCAD error while reading lightning protectors: {ex.ErrorStatus} - {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return OperationResult<double>.Fail("Error while reading lightning protectors: " + ex.Message, ex);
        }
    }

    private static OperationResult<int> CountAreas(Func<Transaction, Database, OperationResult<List<ProtectionAreaReferenceDto>>> findExisting)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<int>.Fail(NoDrawingMessage);

        try
        {
            var existing = DocumentHelper.ReadDrawing(doc, tr => findExisting(tr, doc.Database));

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

    private static OperationResult<string> BuildAreaWithText<T>(bool removeExisting,
        Func<Transaction, Database, OperationResult<List<ProtectionAreaReferenceDto>>> findExisting,
        Func<Transaction, Database, OperationResult<T>> build, Func<int, string> formatRemoved, string builtText) =>
        BuildAreaWithOutcome(removeExisting, findExisting, build, (built, removedCount) =>
        {
            var lines = new List<string>();

            if (removedCount > 0)
                lines.Add(formatRemoved(removedCount).Trim());

            lines.Add(builtText);

            if (!string.IsNullOrEmpty(built.Message))
                lines.Add(built.Message.Trim());

            return lines;
        });

    private static OperationResult<string> BuildAreaWithOutcome<T>(bool removeExisting,
        Func<Transaction, Database, OperationResult<List<ProtectionAreaReferenceDto>>> findExisting,
        Func<Transaction, Database, OperationResult<T>> build, Func<OperationResult<T>, int, List<string>> describe)
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return OperationResult<string>.Fail(NoDrawingMessage);

        try
        {
            var removedCount = 0;

            var built = DocumentHelper.ChangeDrawing(doc, tr =>
            {
                if (removeExisting)
                {
                    var existing = findExisting(tr, doc.Database);
                    removedCount = existing.IsSuccess ? existing.Result.Count : 0;
                }

                return build(tr, doc.Database);
            });

            if (!built.IsSuccess)
                return OperationResult<string>.Fail(built.Message, built.Exception);

            return OperationResult<string>.Ok(string.Join("\n", describe(built, removedCount)));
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

    private static CalculationMethodOption GetMethod(CalculationMethod method) =>
        CalculationMethodOption.All.First(o => o.Method == method);
}
