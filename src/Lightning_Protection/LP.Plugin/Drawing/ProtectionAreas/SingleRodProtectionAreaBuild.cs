using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds the protection area of a single-rod lightning protector; shared by the command and the UI window.</summary>
public static class SingleRodProtectionAreaBuild
{
    /// <summary>Returns the single-rod protection areas of the protector with the given number, without their labels.</summary>
    public static OperationResult<List<ProtectionAreaReferenceDto>> FindExisting(Transaction tr, Database db, int number)
    {
        var found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<List<ProtectionAreaReferenceDto>>.Fail(found.Message);

        return OperationResult<List<ProtectionAreaReferenceDto>>.Ok(
            ProtectionAreaFinder.FindByProtector(tr, db, found.Result.Id).Where(a => !a.IsLabel).ToList());
    }

    /// <summary>
    /// Calculates the protection area of the protector with the given number by the chosen method and draws it with its label in
    /// model space on the protection area and label layers. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<double> Build(Transaction tr, Database db, SingleRodProtectionAreaDto dto)
    {
        var found = LightningProtectorFinder.FindToBuildArea(tr, db, dto.Number);

        if (!found.IsSuccess)
            return OperationResult<double>.Fail(found.Message);

        var protector = found.Result;

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<double>.Fail(service.Message);

        var unitsPerMeter = UnitsHelper.GetUnitsPerMeter(db, out var isUnitless);

        var rod = new SingleRodLightningProtector(
            UnitsHelper.ToMeters(protector.Reference.Position, unitsPerMeter),
            LightningProtectorBlockService.GetProtectorHeight(protector.Data));

        var area = service.Result.GetSingleRodProtectionArea(rod, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<double>.Fail(area.Message, area.Exception);

        var entities = ProtectionAreaDrawer.ToEntities(area.Result, unitsPerMeter);

        if (!entities.IsSuccess)
            return OperationResult<double>.Fail(entities.Message, entities.Exception);

        var layer = ProtectionAreaBuildHelper.EnsureAreaLayers(tr, db);

        if (!layer.IsSuccess)
            return OperationResult<double>.Fail(layer.Message);

        XDataHelper.EnsureRegApp(tr, db, AcadConstants.ProtectionAreaAppName);

        if (dto.RemoveExisting)
            ProtectionAreaBuildHelper.Erase(tr,
                ProtectionAreaFinder.FindByProtector(tr, db, protector.Reference.Id).Select(a => a.Id));

        var radius = area.Result.Points[0].Radius ?? 0;

        var label = ProtectionAreaLabel.ForArea(area.Result, ProtectionAreaKind.SingleRod, unitsPerMeter);
        label.MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name;
        label.ProtectorName = ProtectionAreaBuildHelper.GetDisplayName(protector);
        label.Reliability = dto.Reliability;
        label.HxM = dto.HxM;
        label.RxM = radius;

        ProtectionAreaBuildHelper.Create(tr, db, new ProtectionAreaCreateDto
        {
            Layers = layer.Result,
            Entities = entities.Result,
            Label = ProtectionAreaLabel.ToMText(db, label),
            XData = ProtectionAreaXData.CreateForSingleProtector(protector.Reference.Id.Handle.ToString(), dto),
        });

        return OperationResult<double>.Ok(radius, isUnitless ? ProtectionAreaBuildHelper.UnitlessWarning : null);
    }
}
