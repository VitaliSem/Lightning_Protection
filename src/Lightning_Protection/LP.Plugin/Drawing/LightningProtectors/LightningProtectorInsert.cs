using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Drawing.LightningProtectors.Helpers;
using LP.Plugin.Models.Blocks;
using LP.Plugin.Settings;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Inserts a new lightning protector block; shared by the insert command and the UI window.</summary>
public static class LightningProtectorInsert
{
    /// <summary>
    /// Validates the protector data and inserts its block reference into the current space,
    /// numbered after the existing protectors. The caller commits the transaction on success.
    /// </summary>
    public static OperationResult<LightningProtectorBlockData> Insert(Transaction tr, Database db, LightningProtectorInsertDto dto)
    {
        ObjectId btrId = LightningProtectorBlock.EnsureDefinition(tr, db);

        OperationResult<LightningProtectorBlockData> result = LightningProtectorBlockService.Create(
            new LightningProtectorBlockCreateDto
            {
                ExistingNumbers = LightningProtectorFinder.GetExistingNumbers(tr, db),
                Name = dto.Name,
                Title = dto.Title,
                Type = dto.Type,
                HeightM = dto.HeightM,
                BaseHeightM = dto.BaseHeightM,
                Description = dto.Description,
                DbIdentifier = dto.DbIdentifier,
            });

        if (!result.IsSuccess)
            return result;

        ApplicationSettings settings = PluginSettings.Load();
        OperationResult<ObjectId> layer = LightningProtectorLayer.Ensure(tr, db, settings, isActive: true);

        if (!layer.IsSuccess)
            return OperationResult<LightningProtectorBlockData>.Fail(layer.Message, layer.Exception);

        BlockHelper.InsertAnnotativeBlock(tr, db, new BlockInsertDto
        {
            BlockId = btrId,
            Position = new Point3d(dto.Position.X, dto.Position.Y, dto.Position.Z),
            Layer = settings.ActiveProtectorsLayer,
            AttributeValues = LightningProtectorBlockService.ToAttributeValues(result.Result),
            SpaceId = db.CurrentSpaceId,
            AnnotationScale = db.Cannoscale.Name,
        });

        return result;
    }
}
