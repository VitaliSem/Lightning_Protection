using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors;
using LP.Plugin.Drawing.ProtectionAreas;
using LP.Plugin.Models;
// Core.Application (AcCoreMgd) exists in both targets; the full Application (AcMgd) is not referenced on net8.0
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcException = Autodesk.AutoCAD.Runtime.Exception;

[assembly: CommandClass(typeof(LP.Plugin.Commands.ProtectionAreaCommands))]

namespace LP.Plugin.Commands;

public class ProtectionAreaCommands
{
    [CommandMethod(CommandNames.ProtectionArea.SingleRod)]
    public void BuildSingleRodProtectionArea()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Method, out var methodKeyword)) return;

            CalculationMethodOption method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.Number, out var number)) return;
            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out var hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out var reliabilityKeyword)) return;

            LightningProtectionReliability reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

            OperationResult<LightningProtectorReferenceDto> found;
            List<ProtectionAreaReferenceDto> existing = [];

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                found = LightningProtectorFinder.FindByNumber(tr, db, number);

                if (found.IsSuccess)
                    existing = ProtectionAreaFinder.FindByProtector(tr, db, found.Result.Id);

                tr.Commit();
            }

            if (!found.IsSuccess)
            {
                ed.WriteMessage("\n" + found.Message);
                return;
            }

            var areas = existing.Where(a => !a.IsLabel).ToList();
            var removeExisting = false;

            if (areas.Count > 0)
            {
                if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.ConfirmRemove(number, areas), out var removeKeyword)) return;

                removeExisting = CommonPrompts.IsYes(removeKeyword);
            }

            OperationResult<double> result;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                result = SingleRodProtectionAreaBuild.Build(tr, db, new SingleRodProtectionAreaDto
                {
                    Number = number,
                    HxM = hx,
                    Reliability = reliability,
                    Method = method.Method,
                    RemoveExisting = removeExisting,
                });

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
            }

            if (!string.IsNullOrEmpty(result.Message))
                ed.WriteMessage("\n" + result.Message);

            if (removeExisting && areas.Count > 0)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.Removed, areas.Count, number));

            ed.WriteMessage(ProtectionAreaPrompts.FormatBuilt(number, hx, result.Result, reliability, method));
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
