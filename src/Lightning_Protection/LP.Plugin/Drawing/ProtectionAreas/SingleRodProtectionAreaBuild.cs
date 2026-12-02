using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds the protection area of a single-rod lightning protector; shared by the command and, later, the UI window.</summary>
public static class SingleRodProtectionAreaBuild
{
    /// <summary>
    /// Calculates the protection area of the protector with the given number by the chosen method and draws it with its label in
    /// model space on the protection area layer, first removing the protector's previous rod areas when asked.
    /// The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<double> Build(Transaction tr, Database db, SingleRodProtectionAreaDto dto)
    {
        var found = ProtectionAreaBuildHelper.FindActiveProtector(tr, db, dto.Number);

        if (!found.IsSuccess)
            return OperationResult<double>.Fail(found.Message);

        var protector = found.Result;

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<double>.Fail(service.Message);

        var metersToUnits = UnitsHelper.GetMetersToDrawingUnits(db, out var isUnitless);

        var rod = new SingleRodLightningProtector(
            ProtectionAreaBuildHelper.ToMeters(protector.Reference.Position, metersToUnits),
            LightningProtectorBlockService.GetProtectorHeight(protector.Data));

        var area = service.Result.GetSingleRodProtectionArea(rod, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<double>.Fail(area.Message, area.Exception);

        var entities = ProtectionAreaDrawer.ToEntities(area.Result, metersToUnits);

        if (!entities.IsSuccess)
            return OperationResult<double>.Fail(entities.Message, entities.Exception);

        var layer = ProtectionAreaBuildHelper.EnsureAreaLayer(tr, db);

        if (!layer.IsSuccess)
            return OperationResult<double>.Fail(layer.Message);

        if (dto.RemoveExisting)
            ProtectionAreaBuildHelper.Erase(tr,
                ProtectionAreaFinder.FindByProtector(tr, db, protector.Reference.Id));

        var circle = area.Result.Points[0];
        var radius = circle.Radius ?? 0;

        var label = ProtectionAreaLabel.ForCircle(
            ProtectionAreaDrawer.ToPoint3d(circle.Point, metersToUnits), radius * metersToUnits);
        label.MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name;
        label.ProtectorName = ProtectionAreaBuildHelper.GetDisplayName(protector);
        label.Reliability = dto.Reliability;
        label.HxM = dto.HxM;
        label.RxM = radius;

        ProtectionAreaBuildHelper.Append(tr, db, new ProtectionAreaAppendDto
        {
            LayerId = layer.Result,
            Entities = entities.Result,
            Label = ProtectionAreaLabel.ToMText(db, label),
            XData = ProtectionAreaXData.Create(protector.Reference.Id.Handle.ToString(), dto),
        });

        return OperationResult<double>.Ok(radius, isUnitless ? ProtectionAreaBuildHelper.UnitlessWarning : null);
    }
}
