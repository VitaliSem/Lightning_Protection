using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Plugin.Acad;
using LP.Plugin.Commands.Prompts;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Models.ProtectionAreas;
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

            var method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.Number, out var number)) return;
            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out var hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out var reliabilityKeyword)) return;

            var reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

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

    [CommandMethod(CommandNames.ProtectionArea.SingleWire)]
    public void BuildSingleWireProtectionArea()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Method, out var methodKeyword)) return;

            var method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.FirstSuspensionPoint, out var number1)) return;
            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.SecondSuspensionPoint, out var number2)) return;

            if (number1 == number2)
            {
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.SameSuspensionPoints, number1));
                return;
            }

            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out var hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out var reliabilityKeyword)) return;

            var reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

            OperationResult<LightningProtectorReferenceDto> found1;
            OperationResult<LightningProtectorReferenceDto> found2;
            List<ProtectionAreaReferenceDto> existing = [];

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                found1 = LightningProtectorFinder.FindByNumber(tr, db, number1);
                found2 = LightningProtectorFinder.FindByNumber(tr, db, number2);

                if (found1.IsSuccess && found2.IsSuccess)
                    existing = ProtectionAreaFinder.FindBySpan(tr, db, found1.Result.Id, found2.Result.Id, ProtectionAreaKind.SingleWire);

                tr.Commit();
            }

            if (!found1.IsSuccess || !found2.IsSuccess)
            {
                ed.WriteMessage("\n" + (found1.IsSuccess ? found2.Message : found1.Message));
                return;
            }

            var areas = existing.Where(a => !a.IsLabel).ToList();
            var removeExisting = false;

            if (areas.Count > 0)
            {
                if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.ConfirmRemoveWire(number1, number2, areas), out var removeKeyword)) return;

                removeExisting = CommonPrompts.IsYes(removeKeyword);
            }

            var dto = new ProtectionAreaSpanDto
            {
                Kind = ProtectionAreaKind.SingleWire,
                Number1 = number1,
                Number2 = number2,
                HxM = hx,
                Reliability = reliability,
                Method = method.Method,
                RemoveExisting = removeExisting,
            };

            OperationResult<(double Rx1M, double Rx2M)> result;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                result = SingleWireProtectionAreaBuild.Build(tr, db, dto);

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
            }

            if (!string.IsNullOrEmpty(result.Message))
                ed.WriteMessage("\n" + result.Message);

            if (removeExisting)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.RemovedWire, areas.Count, number1, number2));

            ed.WriteMessage(ProtectionAreaPrompts.FormatBuiltWire(dto, result.Result, method));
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

    [CommandMethod(CommandNames.ProtectionArea.DoubleRod)]
    public void BuildDoubleRodProtectionArea()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Method, out var methodKeyword)) return;

            var method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.FirstRod, out var number1)) return;
            if (!PromptHelper.TryGetPositiveInt(ed, ProtectionAreaPrompts.SecondRod, out var number2)) return;

            if (number1 == number2)
            {
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.SameRods, number1));
                return;
            }

            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out var hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out var reliabilityKeyword)) return;

            var reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

            OperationResult<LightningProtectorReferenceDto> found1;
            OperationResult<LightningProtectorReferenceDto> found2;
            List<ProtectionAreaReferenceDto> existing = [];

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                found1 = LightningProtectorFinder.FindByNumber(tr, db, number1);
                found2 = LightningProtectorFinder.FindByNumber(tr, db, number2);

                if (found1.IsSuccess && found2.IsSuccess)
                    existing = ProtectionAreaFinder.FindBySpan(tr, db, found1.Result.Id, found2.Result.Id, ProtectionAreaKind.DoubleRod);

                tr.Commit();
            }

            if (!found1.IsSuccess || !found2.IsSuccess)
            {
                ed.WriteMessage("\n" + (found1.IsSuccess ? found2.Message : found1.Message));
                return;
            }

            var areas = existing.Where(a => !a.IsLabel).ToList();
            var removeExisting = false;

            if (areas.Count > 0)
            {
                if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.ConfirmRemoveDoubleRod(number1, number2, areas), out var removeKeyword)) return;

                removeExisting = CommonPrompts.IsYes(removeKeyword);
            }

            var dto = new ProtectionAreaSpanDto
            {
                Kind = ProtectionAreaKind.DoubleRod,
                Number1 = number1,
                Number2 = number2,
                HxM = hx,
                Reliability = reliability,
                Method = method.Method,
                RemoveExisting = removeExisting,
            };

            OperationResult<(double Rx1M, double Rx2M)> result;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                result = DoubleRodProtectionAreaBuild.Build(tr, db, dto);

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
            }

            if (!string.IsNullOrEmpty(result.Message))
                ed.WriteMessage("\n" + result.Message);

            if (removeExisting)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.RemovedDoubleRod, areas.Count, number1, number2));

            ed.WriteMessage(ProtectionAreaPrompts.FormatBuiltDoubleRod(dto, result.Result, method));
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

    [CommandMethod(CommandNames.ProtectionArea.Combined)]
    public void BuildCombinedProtectionArea()
    {
        Document? doc = AcApp.DocumentManager.MdiActiveDocument;

        if (doc is null)
            return;

        Database db = doc.Database;
        Editor ed = doc.Editor;

        try
        {
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Method, out var methodKeyword)) return;

            var method = ProtectionAreaPrompts.MethodFromKeyword(methodKeyword);

            if (!PromptHelper.TryGetString(ed, ProtectionAreaPrompts.Numbers, out var numbersText)) return;

            var numbers = ProtectorNumberHelper.Parse(numbersText);

            if (!numbers.IsSuccess)
            {
                ed.WriteMessage("\n" + numbers.Message);
                return;
            }

            if (!PromptHelper.TryGetDouble(ed, ProtectionAreaPrompts.Hx, out var hx)) return;
            if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.Reliability(method), out var reliabilityKeyword)) return;

            var reliability = ProtectionAreaPrompts.ReliabilityFromKeyword(method, reliabilityKeyword);

            var protectorIds = new List<ObjectId>();
            List<ProtectionAreaReferenceDto> existing = [];

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                foreach (var number in numbers.Result)
                {
                    var found = LightningProtectorFinder.FindByNumber(tr, db, number);

                    if (!found.IsSuccess)
                    {
                        ed.WriteMessage("\n" + found.Message);
                        return;
                    }

                    protectorIds.Add(found.Result.Id);
                }

                existing = ProtectionAreaFinder.FindCombined(tr, db, protectorIds);

                tr.Commit();
            }

            var areas = existing.Where(a => !a.IsLabel).ToList();
            var removeExisting = false;

            if (areas.Count > 0)
            {
                if (!PromptHelper.TryGetKeyword(ed, ProtectionAreaPrompts.ConfirmRemoveCombined(areas), out var removeKeyword)) return;

                removeExisting = CommonPrompts.IsYes(removeKeyword);
            }

            var dto = new CombinedProtectionAreaDto
            {
                Numbers = numbers.Result,
                HxM = hx,
                Reliability = reliability,
                Method = method.Method,
                RemoveExisting = removeExisting,
            };

            OperationResult<CombinedProtectionAreaResultDto> result;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                result = CombinedProtectionAreaBuild.Build(tr, db, dto);

                if (!result.IsSuccess)
                {
                    ed.WriteMessage("\n" + result.Message);
                    return;
                }

                tr.Commit();
            }

            if (!string.IsNullOrEmpty(result.Result.Warning))
                ed.WriteMessage("\n" + result.Result.Warning);

            if (removeExisting)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.RemovedCombined, areas.Count));

            if (result.Result.BeyondLmaxCount > 0)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.BeyondLmax, result.Result.BeyondLmaxCount));

            foreach (var skipped in result.Result.SkippedPairs)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.SkippedPair, skipped));

            if (result.Result.UnpairedNumbers.Count > 0)
                ed.WriteMessage(string.Format(ProtectionAreaPrompts.Unpaired, ProtectionAreaPrompts.FormatNumbers(result.Result.UnpairedNumbers)));

            ed.WriteMessage(ProtectionAreaPrompts.FormatBuiltCombined(dto, result.Result, method));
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
