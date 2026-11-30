using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Constants;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors;
using LP.Plugin.Models;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Builds the protection area of a single-rod lightning protector; shared by the command and, later, the UI window.</summary>
public static class SingleRodProtectionAreaBuild
{
    /// <summary>
    /// Calculates the protection area of the protector with the given number by the chosen method and draws it with its label in
    /// model space on the protection area layer, first removing the protector's previous areas when asked.
    /// Returns the protection radius in metres; the message carries a warning when the drawing has no units.
    /// The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<double> Build(Transaction tr, Database db, SingleRodProtectionAreaDto dto)
    {
        OperationResult<LightningProtectorReferenceDto> found = LightningProtectorFinder.FindByNumber(tr, db, dto.Number);

        if (!found.IsSuccess)
            return OperationResult<double>.Fail(found.Message);

        LightningProtectorReferenceDto reference = found.Result;

        if (reference.LayoutName is not null)
            return OperationResult<double>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is on layout '{1}'; protection areas are built in model space only.",
                dto.Number, reference.LayoutName));

        OperationResult<LightningProtectorBlockData> data = LightningProtectorBlockService.FromAttributeValues(reference.AttributeValues);

        if (!data.IsSuccess)
            return OperationResult<double>.Fail(data.Message);

        if (!data.Result.IsActive)
            return OperationResult<double>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is inactive; activate it to build its protection area.", dto.Number));

        OperationResult<ILightningProtectionService> service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<double>.Fail(service.Message);

        var protector = new SingleRodLightningProtector(
            new Point3D(reference.Position.X, reference.Position.Y, reference.Position.Z),
            LightningProtectorBlockService.GetProtectorHeight(data.Result));

        OperationResult<ProtectionArea> area = service.Result.GetSingleRodProtectionArea(protector, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<double>.Fail(area.Message, area.Exception);

        double metersToUnits = UnitsHelper.GetMetersToDrawingUnits(db, out bool isUnitless);

        OperationResult<List<Entity>> entities = ProtectionAreaDrawer.ToEntities(area.Result, metersToUnits);

        if (!entities.IsSuccess)
            return OperationResult<double>.Fail(entities.Message);

        ObjectId layerId = LayerHelper.EnsureLayer(tr, db, new LayerDto
        {
            Name = LayerConstants.ProtectionAreas,
            ColorIndex = 1,
            Description = "Lightning protection areas",
        });

        if (((LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead)).IsLocked)
            return OperationResult<double>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Layer {0} is locked; unlock it to build the protection area.", LayerConstants.ProtectionAreas));

        XDataHelper.EnsureRegApp(tr, db, AcadConstants.ProtectionAreaAppName);

        if (dto.RemoveExisting)
        {
            foreach (ProtectionAreaReferenceDto existing in ProtectionAreaFinder.FindByProtector(tr, db, reference.Id))
                tr.GetObject(existing.Id, OpenMode.ForWrite).Erase();
        }

        var modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);
        TypedValue[] xdata = ProtectionAreaXData.Create(reference.Id.Handle.ToString(), dto);

        ProtectionPoint circle = area.Result.Points[0];
        var radius = circle.Radius ?? 0;

        MText label = ProtectionAreaLabel.ToMText(db,
            new ProtectionAreaLabelDto
            {
                CircleCenter = new Point3d(circle.Point.X, circle.Point.Y, circle.Point.Z),
                CircleRadius = radius * metersToUnits,
                MethodName = CalculationMethodOption.All.First(o => o.Method == dto.Method).Name,
                ProtectorName = string.IsNullOrWhiteSpace(data.Result.Name) ? "#" + dto.Number : data.Result.Name,
                Reliability = dto.Reliability,
                HxM = dto.HxM,
                RxM = radius,
            });

        foreach (Entity entity in entities.Result.Append(label))
        {
            entity.SetDatabaseDefaults(db);
            entity.LayerId = layerId;
            entity.ColorIndex = 256;

            modelSpace.AppendEntity(entity);
            tr.AddNewlyCreatedDBObject(entity, true);

            XDataHelper.SetValues(entity, AcadConstants.ProtectionAreaAppName, xdata);
        }

        ProtectionAreaLabel.MakeAnnotative(db, label);

        return OperationResult<double>.Ok(radius, isUnitless
            ? "The drawing has no insertion units (INSUNITS = 0); the area is drawn in metres."
            : null);
    }
}
