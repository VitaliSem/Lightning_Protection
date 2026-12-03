using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Steps shared by the protection area builds: protector display name, the area layer and appending the entities.</summary>
public static class ProtectionAreaBuildHelper
{
    public const string UnitlessWarning = "The drawing has no insertion units (INSUNITS = 0); the area is drawn in metres.";

    public static string GetDisplayName(LightningProtectorDto protector) =>
        string.IsNullOrWhiteSpace(protector.Data.Name) ? "#" + protector.Data.Number : protector.Data.Name;

    /// <summary>Creates the protection area layer when missing; fails when it is locked.</summary>
    public static OperationResult<ObjectId> EnsureAreaLayer(Transaction tr, Database db)
    {
        ObjectId layerId = LayerHelper.EnsureLayer(tr, db, new LayerDto
        {
            Name = LayerConstants.ProtectionAreas,
            ColorIndex = 1,
            Description = "Lightning protection areas",
        });

        if (LayerHelper.IsLocked(tr, layerId))
            return OperationResult<ObjectId>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Layer {0} is locked; unlock it to build the protection area.", LayerConstants.ProtectionAreas));

        return OperationResult<ObjectId>.Ok(layerId);
    }

    public static void Erase(Transaction tr, IEnumerable<ProtectionAreaReferenceDto> areas)
    {
        foreach (ProtectionAreaReferenceDto area in areas)
            tr.GetObject(area.Id, OpenMode.ForWrite).Erase();
    }

    /// <summary>
    /// Creates the area in the drawing: adds its entities and their label to model space on the area layer, links each
    /// to its protectors through extended data and makes the label annotative.
    /// </summary>
    public static void Create(Transaction tr, Database db, ProtectionAreaCreateDto dto)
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

        TextHelper.MakeAnnotative(db, dto.Label);
    }
}
