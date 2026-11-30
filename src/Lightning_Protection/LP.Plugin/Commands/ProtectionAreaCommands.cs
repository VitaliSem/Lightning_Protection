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
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Method, out string? methodKeyword)) return;

            CalculationMethodOption method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.Number, out var number)) return;
            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out double hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out string? reliabilityKeyword)) return;

            LightningProtectionReliability reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

            using Transaction tr = db.TransactionManager.StartTransaction();

            OperationResult<double> result = SingleRodProtectionAreaBuild.Build(tr, db, new SingleRodProtectionAreaDto
            {
                Number = number,
                HxM = hx,
                Reliability = reliability,
                Method = method.Method,
            });

            if (!result.IsSuccess)
            {
                ed.WriteMessage("\n" + result.Message);
                return;
            }

            tr.Commit();

            if (!string.IsNullOrEmpty(result.Message))
                ed.WriteMessage("\n" + result.Message);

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
