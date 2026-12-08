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

    public static void Erase(Transaction tr, IEnumerable<ObjectId> ids)
    {
        foreach (ObjectId id in ids)
            tr.GetObject(id, OpenMode.ForWrite).Erase();
    }

    /// <summary>
    /// Erases every protection area of any kind the protector takes part in, labels included; returns how many areas
    /// were removed.
    /// </summary>
    public static OperationResult<int> RemoveForProtector(Transaction tr, Database db, ObjectId protectorId, int number)
    {
        var links = ProtectionAreaFinder.FindAllByProtector(tr, db, protectorId);

        if (links.Count == 0)
            return OperationResult<int>.Ok(0);

        ObjectId layerId = LayerHelper.GetLayerId(tr, db, LayerConstants.ProtectionAreas);

        if (!layerId.IsNull && LayerHelper.IsLocked(tr, layerId))
            return OperationResult<int>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Layer {0} is locked; unlock it to delete the protection areas of lightning protector #{1}.",
                LayerConstants.ProtectionAreas, number));

        Erase(tr, links.Select(a => a.Id));

        return OperationResult<int>.Ok(ProtectionAreaFinder.Count(links));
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
