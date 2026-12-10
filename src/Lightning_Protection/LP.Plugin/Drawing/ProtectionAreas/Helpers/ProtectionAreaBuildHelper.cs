using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Models.ProtectionAreas;
using LP.Plugin.Settings;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Steps shared by the protection area builds: protector display name, the area layer and appending the entities.</summary>
public static class ProtectionAreaBuildHelper
{
    public const string UnitlessWarning = "The drawing has no insertion units (INSUNITS = 0); the area is drawn in metres.";

    public static string GetDisplayName(LightningProtectorDto protector) =>
        string.IsNullOrWhiteSpace(protector.Data.Name) ? "#" + protector.Data.Number : protector.Data.Name;

    /// <summary>
    /// Creates the protection area layer and the area label layer named in the settings when missing; fails when
    /// either is locked.
    /// </summary>
    public static OperationResult<ProtectionAreaLayersDto> EnsureAreaLayers(Transaction tr, Database db)
    {
        ApplicationSettings settings = PluginSettings.Load();

        var layers = new ProtectionAreaLayersDto
        {
            AreaLayerId = LayerHelper.EnsureLayer(tr, db, new LayerDto
            {
                Name = settings.ProtectionAreasLayer,
                ColorIndex = 1,
                Description = "Lightning protection areas",
            }),
            LabelLayerId = LayerHelper.EnsureLayer(tr, db, new LayerDto
            {
                Name = settings.ProtectionAreaLabelsLayer,
                ColorIndex = 7,
                Description = "Lightning protection area labels",
            }),
        };

        foreach (var (layerId, name) in new[] { (layers.AreaLayerId, settings.ProtectionAreasLayer), (layers.LabelLayerId, settings.ProtectionAreaLabelsLayer) })
        {
            if (LayerHelper.IsLocked(tr, layerId))
                return OperationResult<ProtectionAreaLayersDto>.Fail(string.Format(CultureInfo.InvariantCulture,
                    "Layer {0} is locked; unlock it to build the protection area.", name));
        }

        return OperationResult<ProtectionAreaLayersDto>.Ok(layers);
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

        foreach (var link in links)
        {
            var entity = (Entity)tr.GetObject(link.Id, OpenMode.ForRead);

            if (LayerHelper.IsLocked(tr, entity.LayerId))
                return OperationResult<int>.Fail(string.Format(CultureInfo.InvariantCulture,
                    "Layer {0} is locked; unlock it to delete the protection areas of lightning protector #{1}.",
                    entity.Layer, number));
        }

        Erase(tr, links.Select(a => a.Id));

        return OperationResult<int>.Ok(ProtectionAreaFinder.Count(links));
    }

    /// <summary>
    /// Creates the area in the drawing: adds its entities to model space on the area layer and their label on the label
    /// layer, links each to its protectors through extended data and makes the label annotative.
    /// </summary>
    public static void Create(Transaction tr, Database db, ProtectionAreaCreateDto dto)
    {
        BlockTableRecord modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);

        foreach (Entity entity in dto.Entities.Append(dto.Label))
        {
            entity.SetDatabaseDefaults(db);
            entity.LayerId = entity == dto.Label ? dto.Layers.LabelLayerId : dto.Layers.AreaLayerId;
            LayerHelper.SetByLayer(entity);

            modelSpace.AppendEntity(entity);
            tr.AddNewlyCreatedDBObject(entity, true);

            XDataHelper.SetValues(entity, AcadConstants.ProtectionAreaAppName, dto.XData);
        }

        TextHelper.MakeAnnotative(db, dto.Label);
    }
}
