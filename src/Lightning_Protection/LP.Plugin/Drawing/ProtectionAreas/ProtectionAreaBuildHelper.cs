using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Drawing.LightningProtectors;
using LP.Plugin.Models;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Steps shared by the protection area builds: protector lookup, the area layer, units and appending the entities.</summary>
public static class ProtectionAreaBuildHelper
{
    public const string UnitlessWarning = "The drawing has no insertion units (INSUNITS = 0); the area is drawn in metres.";

    /// <summary>
    /// Finds the protector with the given number and checks that it can carry a protection area:
    /// it is in model space, its attributes are valid and it is active.
    /// </summary>
    public static OperationResult<AreaProtectorDto> FindActiveProtector(Transaction tr, Database db, int number)
    {
        var found = LightningProtectorFinder.FindByNumber(tr, db, number);

        if (!found.IsSuccess)
            return OperationResult<AreaProtectorDto>.Fail(found.Message);

        var reference = found.Result;

        if (reference.LayoutName is not null)
            return OperationResult<AreaProtectorDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is on layout '{1}'; protection areas are built in model space only.",
                number, reference.LayoutName));

        var data = LightningProtectorBlockService.FromAttributeValues(reference.AttributeValues);

        if (!data.IsSuccess)
            return OperationResult<AreaProtectorDto>.Fail(data.Message);

        if (!data.Result.IsActive)
            return OperationResult<AreaProtectorDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is inactive; activate it to build its protection area.", number));

        return OperationResult<AreaProtectorDto>.Ok(new AreaProtectorDto { Reference = reference, Data = data.Result });
    }

    public static string GetDisplayName(AreaProtectorDto protector) =>
        string.IsNullOrWhiteSpace(protector.Data.Name) ? "#" + protector.Data.Number : protector.Data.Name;

    public static Point3D ToMeters(Point3d point, double metersToDrawingUnits) =>
        new(point.X / metersToDrawingUnits, point.Y / metersToDrawingUnits, point.Z / metersToDrawingUnits);

    /// <summary>Creates the protection area layer when missing; fails when it is locked.</summary>
    public static OperationResult<ObjectId> EnsureAreaLayer(Transaction tr, Database db)
    {
        ObjectId layerId = LayerHelper.EnsureLayer(tr, db, new LayerDto
        {
            Name = LayerConstants.ProtectionAreas,
            ColorIndex = 1,
            Description = "Lightning protection areas",
        });

        if (((LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead)).IsLocked)
            return OperationResult<ObjectId>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Layer {0} is locked; unlock it to build the protection area.", LayerConstants.ProtectionAreas));

        XDataHelper.EnsureRegApp(tr, db, AcadConstants.ProtectionAreaAppName);

        return OperationResult<ObjectId>.Ok(layerId);
    }

    public static void Erase(Transaction tr, IEnumerable<ProtectionAreaReferenceDto> areas)
    {
        foreach (ProtectionAreaReferenceDto area in areas)
            tr.GetObject(area.Id, OpenMode.ForWrite).Erase();
    }

    /// <summary>
    /// Appends the area entities and their label to model space on the area layer, links each to its protectors
    /// through extended data and makes the label annotative.
    /// </summary>
    public static void Append(Transaction tr, Database db, ProtectionAreaAppendDto dto)
    {
        BlockTableRecord modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);

        foreach (Entity entity in dto.Entities.Append(dto.Label))
        {
            entity.SetDatabaseDefaults(db);
            entity.LayerId = dto.LayerId;
            entity.ColorIndex = 256;

            modelSpace.AppendEntity(entity);
            tr.AddNewlyCreatedDBObject(entity, true);

            XDataHelper.SetValues(entity, AcadConstants.ProtectionAreaAppName, dto.XData);
        }

        ProtectionAreaLabel.MakeAnnotative(db, dto.Label);
    }
}
