using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Drawing.ProtectionAreas.Helpers;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds the protection area of a double-rod lightning protector formed by two protectors; shared by the command and the UI window.</summary>
public static class DoubleRodProtectionAreaBuild
{
    /// <summary>Returns the double-rod protection areas of the two protectors with the given numbers, without their labels.</summary>
    public static OperationResult<List<ProtectionAreaReferenceDto>> FindExisting(Transaction tr, Database db, int number1, int number2)
    {
        var found1 = LightningProtectorFinder.FindByNumber(tr, db, number1);

        if (!found1.IsSuccess)
            return OperationResult<List<ProtectionAreaReferenceDto>>.Fail(found1.Message);

        var found2 = LightningProtectorFinder.FindByNumber(tr, db, number2);

        if (!found2.IsSuccess)
            return OperationResult<List<ProtectionAreaReferenceDto>>.Fail(found2.Message);

        return OperationResult<List<ProtectionAreaReferenceDto>>.Ok(ProtectionAreaFinder
            .FindBySpan(tr, db, found1.Result.Id, found2.Result.Id, ProtectionAreaKind.DoubleRod)
            .Where(a => !a.IsLabel).ToList());
    }

    /// <summary>
    /// Calculates the protection area of the two protectors with the given numbers as a double rod by the chosen method and
    /// draws its outlines (one around both rods, or one per rod) with one label in model space on the protection area and label layers.
    /// The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<(double Rx1M, double Rx2M)> Build(Transaction tr, Database db, ProtectionAreaSpanDto dto)
    {
        if (dto.Kind != ProtectionAreaKind.DoubleRod)
            return Fail($"A double rod area cannot be built as {dto.Kind}.");

        if (dto.Number1 == dto.Number2)
            return Fail(string.Format(CultureInfo.InvariantCulture,
                "The double rod needs two different lightning protectors; #{0} was given twice.", dto.Number1));

        var found1 = LightningProtectorFinder.FindToBuildArea(tr, db, dto.Number1);

        if (!found1.IsSuccess)
            return Fail(found1.Message);

        var found2 = LightningProtectorFinder.FindToBuildArea(tr, db, dto.Number2);

        if (!found2.IsSuccess)
            return Fail(found2.Message);

        var protector1 = found1.Result;
        var protector2 = found2.Result;

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return Fail(service.Message);

        var unitsPerMeter = UnitsHelper.GetUnitsPerMeter(db, out var isUnitless);

        var rod1 = new SingleRodLightningProtector(UnitsHelper.ToMeters(protector1.Reference.Position, unitsPerMeter),
            LightningProtectorBlockService.GetProtectorHeight(protector1.Data));
        var rod2 = new SingleRodLightningProtector(UnitsHelper.ToMeters(protector2.Reference.Position, unitsPerMeter),
            LightningProtectorBlockService.GetProtectorHeight(protector2.Data));

        var area = service.Result.GetDoubleRodProtectionArea(new DoubleRodLightningProtector(rod1, rod2), dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return Fail(area.Message, area.Exception);

        var radii = (Rx1M: GetRadius(area.Result, rod1.Position), Rx2M: GetRadius(area.Result, rod2.Position));

        var entities = ProtectionAreaDrawer.ToEntities(area.Result, unitsPerMeter);

        if (!entities.IsSuccess)
            return Fail(entities.Message, entities.Exception);

        var layer = ProtectionAreaBuildHelper.EnsureAreaLayers(tr, db);

        if (!layer.IsSuccess)
            return Fail(layer.Message);

        XDataHelper.EnsureRegApp(tr, db, AcadConstants.ProtectionAreaAppName);

        if (dto.RemoveExisting)
            ProtectionAreaBuildHelper.Erase(tr,
                ProtectionAreaFinder.FindBySpan(tr, db, protector1.Reference.Id, protector2.Reference.Id, dto.Kind).Select(a => a.Id));

        var label = ProtectionAreaLabel.ForArea(area.Result, dto.Kind, unitsPerMeter);
        label.MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name;
        label.ProtectorName = ProtectionAreaBuildHelper.GetDisplayName(protector1) + " – " + ProtectionAreaBuildHelper.GetDisplayName(protector2);
        label.Reliability = dto.Reliability;
        label.HxM = dto.HxM;
        label.RxM = radii.Rx1M;
        label.Rx2M = radii.Rx2M;

        ProtectionAreaBuildHelper.Create(tr, db, new ProtectionAreaCreateDto
        {
            Layers = layer.Result,
            Entities = entities.Result,
            Label = ProtectionAreaLabel.ToMText(db, label),
            XData = ProtectionAreaXData.CreateForDoubleProtectors(protector1.Reference.Id.Handle.ToString(), protector2.Reference.Id.Handle.ToString(), dto),
        });

        return OperationResult<(double Rx1M, double Rx2M)>.Ok(radii,
            isUnitless ? ProtectionAreaBuildHelper.UnitlessWarning : null);
    }

    private static double GetRadius(ProtectionArea area, Point3D rod)
    {
        foreach (var point in area.Points)
        {
            if (point.Radius is not double radius)
                continue;

            var distance = GeometryService.Get2DDistance(point.Point, rod);

            if (distance < ToleranceConstants.DisplayedLength || Math.Abs(distance - radius) < ToleranceConstants.DisplayedLength)
                return radius;
        }

        return 0;
    }

    private static OperationResult<(double Rx1M, double Rx2M)> Fail(string message, Exception? exception = null) =>
        OperationResult<(double Rx1M, double Rx2M)>.Fail(message, exception);
}
