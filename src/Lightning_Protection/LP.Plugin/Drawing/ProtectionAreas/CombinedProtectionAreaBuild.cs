using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds one combined protection area of several lightning protectors working as double rods.</summary>
public static class CombinedProtectionAreaBuild
{
    /// <summary>Returns the combined protection areas (labels left out) linked to exactly the protectors with the given numbers.</summary>
    public static OperationResult<List<ProtectionAreaReferenceDto>> FindExisting(Transaction tr, Database db, IEnumerable<int> numbers)
    {
        var protectorIds = new List<ObjectId>();

        foreach (var number in numbers)
        {
            var found = LightningProtectorFinder.FindByNumber(tr, db, number);

            if (!found.IsSuccess)
                return OperationResult<List<ProtectionAreaReferenceDto>>.Fail(found.Message);

            protectorIds.Add(found.Result.Id);
        }

        return OperationResult<List<ProtectionAreaReferenceDto>>.Ok(ProtectionAreaFinder
            .FindCombined(tr, db, protectorIds)
            .Where(a => !a.IsLabel).ToList());
    }

    /// <summary>
    /// Calculates the double rod area of every pair of the listed protectors that work together by the chosen method,
    /// unites them into one area and draws its boundaries (outer outlines and holes) with one label in model space on
    /// the protection area and label layers. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<CombinedProtectionAreaResultDto> Build(Transaction tr, Database db, CombinedProtectionAreaDto dto)
    {
        var numbers = dto.Numbers.Distinct().ToList();

        if (numbers.Count < 2)
            return Fail("A combined protection area needs at least two different lightning protectors.");

        var protectors = new List<LightningProtectorDto>();

        foreach (var number in numbers)
        {
            var found = LightningProtectorFinder.FindToBuildArea(tr, db, number);

            if (!found.IsSuccess)
                return Fail(found.Message);

            protectors.Add(found.Result);
        }

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return Fail(service.Message);

        var unitsPerMeter = UnitsHelper.GetUnitsPerMeter(db, out var isUnitless);

        var rods = protectors
            .Select(p => new SingleRodLightningProtector(UnitsHelper.ToMeters(p.Reference.Position, unitsPerMeter),
                LightningProtectorBlockService.GetProtectorHeight(p.Data)))
            .ToList();

        var areas = service.Result.GetCombinedProtectionAreas(rods, dto.Reliability, dto.HxM);

        if (!areas.IsSuccess)
            return Fail(areas.Message, areas.Exception);

        var curves = new List<Curve>();

        foreach (var pair in areas.Result.Pairs)
        {
            var entities = ProtectionAreaDrawer.ToEntities(pair.Area, unitsPerMeter);

            if (!entities.IsSuccess)
            {
                curves.ForEach(c => c.Dispose());
                return Fail(entities.Message, entities.Exception);
            }

            curves.AddRange(entities.Result.Cast<Curve>());
        }

        var union = RegionHelper.Union(curves);

        if (!union.IsSuccess)
            return Fail(union.Message, union.Exception);

        OperationResult<List<Polyline>> outlines;

        using (union.Result)
            outlines = RegionHelper.ToPolylines(union.Result);

        if (!outlines.IsSuccess)
            return Fail(outlines.Message, outlines.Exception);

        var layer = ProtectionAreaBuildHelper.EnsureAreaLayers(tr, db);

        if (!layer.IsSuccess)
        {
            outlines.Result.ForEach(p => p.Dispose());
            return Fail(layer.Message);
        }

        XDataHelper.EnsureRegApp(tr, db, AcadConstants.ProtectionAreaAppName);

        if (dto.RemoveExisting)
            ProtectionAreaBuildHelper.Erase(tr,
                ProtectionAreaFinder.FindCombined(tr, db, protectors.Select(p => p.Reference.Id)).Select(a => a.Id));

        var paired = areas.Result.Pairs
            .SelectMany(p => new[] { p.Index1, p.Index2 })
            .Distinct()
            .OrderBy(i => i)
            .Select(i => protectors[i])
            .ToList();

        var label = ProtectionAreaLabel.ForCombined(outlines.Result);
        label.MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name;
        label.ProtectorName = string.Join(", ", paired.Select(ProtectionAreaBuildHelper.GetDisplayName));
        label.Reliability = dto.Reliability;
        label.HxM = dto.HxM;

        ProtectionAreaBuildHelper.Create(tr, db, new ProtectionAreaCreateDto
        {
            Layers = layer.Result,
            Entities = outlines.Result.Cast<Entity>().ToList(),
            Label = ProtectionAreaLabel.ToMText(db, label),
            XData = ProtectionAreaXData.CreateForCombined(
                paired.Select(p => (p.Reference.Id.Handle.ToString(), p.Data.Number)).ToList(), dto),
        });

        return OperationResult<CombinedProtectionAreaResultDto>.Ok(new CombinedProtectionAreaResultDto
        {
            PairCount = areas.Result.Pairs.Count,
            OutlineCount = outlines.Result.Count,
            PairedNumbers = paired.Select(p => p.Data.Number).ToList(),
            UnpairedNumbers = areas.Result.UnpairedIndices.Select(i => protectors[i].Data.Number).ToList(),
            BeyondLmaxCount = areas.Result.SkippedPairs.Count(s => s.IsBeyondLmax),
            SkippedPairs = areas.Result.SkippedPairs
                .Where(s => !s.IsBeyondLmax)
                .Select(s => string.Format(CultureInfo.InvariantCulture, "#{0} – #{1}: {2}",
                    protectors[s.Index1].Data.Number, protectors[s.Index2].Data.Number, s.Message))
                .ToList(),
            Warning = isUnitless ? ProtectionAreaBuildHelper.UnitlessWarning : null,
        });
    }

    private static OperationResult<CombinedProtectionAreaResultDto> Fail(string message, Exception? exception = null) =>
        OperationResult<CombinedProtectionAreaResultDto>.Fail(message, exception);
}
