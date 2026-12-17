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
        ApplicationSettings settings = PluginSettings.Load();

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

        OperationResult<ObjectId> layer = LightningProtectorLayer.Ensure(tr, db, settings, isActive: true);

        if (!layer.IsSuccess)
            return OperationResult<LightningProtectorBlockData>.Fail(layer.Message, layer.Exception);

        OperationResult<ObjectId> definition = LightningProtectorBlock.EnsureDefinition(tr, db, settings);

        BlockHelper.InsertAnnotativeBlock(tr, db, new BlockInsertDto
        {
            BlockId = definition.Result,
            Position = new Point3d(dto.Position.X, dto.Position.Y, dto.Position.Z),
            Layer = settings.ActiveProtectorsLayer,
            AttributeValues = LightningProtectorBlockService.ToAttributeValues(result.Result),
            SpaceId = db.CurrentSpaceId,
            AnnotationScale = db.Cannoscale.Name,
        });

        return definition.Message is null ? result : OperationResult<LightningProtectorBlockData>.Ok(result.Result, definition.Message);
    }
}
