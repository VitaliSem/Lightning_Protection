using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds the protection area of a single-wire lightning protector spanned between two protectors (suspension points).</summary>
public static class SingleWireProtectionAreaBuild
{
    /// <summary>
    /// Calculates the protection area of the wire between the protectors with the given numbers by the chosen method and draws
    /// its outline with a label in model space on the protection area layer, first removing the span's previous wire areas
    /// when asked. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<SingleWireProtectionAreaResultDto> Build(Transaction tr, Database db, SingleWireProtectionAreaDto dto)
    {
        if (dto.Number1 == dto.Number2)
            return Fail(string.Format(CultureInfo.InvariantCulture,
                "The wire needs two different suspension points; #{0} was given twice.", dto.Number1));

        var found1 = ProtectionAreaBuildHelper.FindActiveProtector(tr, db, dto.Number1);

        if (!found1.IsSuccess)
            return Fail(found1.Message);

        var found2 = ProtectionAreaBuildHelper.FindActiveProtector(tr, db, dto.Number2);

        if (!found2.IsSuccess)
            return Fail(found2.Message);

        var protector1 = found1.Result;
        var protector2 = found2.Result;

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return Fail(service.Message);

        var metersToUnits = UnitsHelper.GetMetersToDrawingUnits(db, out var isUnitless);

        var pin1 = ProtectionAreaBuildHelper.ToMeters(protector1.Reference.Position, metersToUnits);
        var pin2 = ProtectionAreaBuildHelper.ToMeters(protector2.Reference.Position, metersToUnits);

        var wire = new SingleWireLightningProtector(
            pin1, LightningProtectorBlockService.GetProtectorHeight(protector1.Data),
            pin2, LightningProtectorBlockService.GetProtectorHeight(protector2.Data));

        var area = service.Result.GetSingleWireProtectionArea(wire, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return Fail(area.Message, area.Exception);

        var radii = GetRadii(area.Result);

        var entities = ProtectionAreaDrawer.ToEntities(area.Result, metersToUnits);

        if (!entities.IsSuccess)
            return Fail(entities.Message, entities.Exception);

        var layer = ProtectionAreaBuildHelper.EnsureAreaLayer(tr, db);

        if (!layer.IsSuccess)
            return Fail(layer.Message);

        if (dto.RemoveExisting)
            ProtectionAreaBuildHelper.Erase(tr,
                ProtectionAreaFinder.FindBySpan(tr, db, protector1.Reference.Id, protector2.Reference.Id));

        var label = GetLabelPlacement(area.Result, pin1, pin2, metersToUnits);
        label.MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name;
        label.ProtectorName = ProtectionAreaBuildHelper.GetDisplayName(protector1) + " – " + ProtectionAreaBuildHelper.GetDisplayName(protector2);
        label.Reliability = dto.Reliability;
        label.HxM = dto.HxM;
        label.RxM = radii.Rx1M;
        label.Rx2M = radii.Rx2M;

        ProtectionAreaBuildHelper.Append(tr, db, new ProtectionAreaAppendDto
        {
            LayerId = layer.Result,
            Entities = entities.Result,
            Label = ProtectionAreaLabel.ToMText(db, label),
            XData = ProtectionAreaXData.Create(protector1.Reference.Id.Handle.ToString(), protector2.Reference.Id.Handle.ToString(), dto),
        });

        return OperationResult<SingleWireProtectionAreaResultDto>.Ok(radii,
            isUnitless ? ProtectionAreaBuildHelper.UnitlessWarning : null);
    }

    private static SingleWireProtectionAreaResultDto GetRadii(ProtectionArea area) => new()
    {
        Rx1M = area.Points[3].Radius ?? 0,
        Rx2M = area.Points[1].Radius ?? 0,
    };

    private static ProtectionAreaLabelDto GetLabelPlacement(ProtectionArea area, Point3D pin1, Point3D pin2, double metersToUnits)
    {
        var points = area.Points;

        Point3d Scaled(Point3D p) => new(p.X * metersToUnits, p.Y * metersToUnits, 0);

        // tangent lines: vertex 0 → 1 and vertex 2 → 3
        Point3d middle1 = Midpoint(Scaled(points[0].Point), Scaled(points[1].Point));
        Point3d middle2 = Midpoint(Scaled(points[2].Point), Scaled(points[3].Point));
        Point3d anchor = middle1.Y <= middle2.Y ? middle1 : middle2;
        Point3d wireMiddle = Midpoint(Scaled(pin1), Scaled(pin2));

        Vector3d direction = anchor - wireMiddle;

        return new ProtectionAreaLabelDto
        {
            Anchor = anchor,
            Direction = direction.Length > Tolerance.Global.EqualPoint ? direction : -Vector3d.YAxis,
        };
    }

    private static Point3d Midpoint(Point3d a, Point3d b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2, 0);

    private static OperationResult<SingleWireProtectionAreaResultDto> Fail(string message, Exception? exception = null) =>
        OperationResult<SingleWireProtectionAreaResultDto>.Fail(message, exception);
}
