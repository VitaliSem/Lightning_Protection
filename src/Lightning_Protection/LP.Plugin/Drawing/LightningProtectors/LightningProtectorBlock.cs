using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Core.Services;
using LP.Plugin.Acad;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Drawing.LightningProtectors;

/// <summary>Annotative lightning protector block named by the settings, with the built-in look or that of a block from another drawing.</summary>
public static class LightningProtectorBlock
{
    private const double CircleRadius = 5.0;
    private const double CrossLineLength = 15.0;
    private const double TextHeight = 2.5;
    private const double TextOffsetX = 10.0;
    private const double LineSpacing = 4.0;

    private const string FallbackMessage =
        "The protector block from the settings could not be used ({0}); the built-in block was inserted instead.";

    /// <summary>Returns the protector block definition, creating it with the look chosen in the settings when missing.</summary>
    public static OperationResult<ObjectId> EnsureDefinition(Transaction tr, Database db, ApplicationSettings settings)
    {
        ObjectId id = BlockHelper.GetBlockId(tr, db, settings.ProtectorBlockName);

        if (!id.IsNull)
            return OperationResult<ObjectId>.Ok(id);

        id = BlockHelper.EnsureBlock(tr, db, new BlockDefinitionDto
        {
            Name = settings.ProtectorBlockName,
            Origin = Point3d.Origin,
            Entities = [.. BuiltInGeometry(db), .. AttributeDefinitions().Select(a => BlockAttributeHelper.NewByLayerAttributeDefinition(db, a))],
            Description = "Lightning protector",
            Annotative = true,
        });

        if (settings.BlockSource is null)
            return OperationResult<ObjectId>.Ok(id);

        OperationResult<bool> replaced = ReplaceAppearance(tr, db, id, settings.BlockSource);

        if (!replaced.IsSuccess)
            return OperationResult<ObjectId>.Ok(id, string.Format(FallbackMessage, replaced.Message));

        BlockAttributeHelper.SetTextStyle(tr, db, id, db.Textstyle);

        return OperationResult<ObjectId>.Ok(id);
    }

    /// <summary>Replaces the look of the protector block definition with a source block, or with the built-in look.</summary>
    public static OperationResult<bool> ReplaceAppearance(Transaction tr, Database db, ObjectId definitionId, BlockSource? source)
    {
        if (source is null)
            return BlockReplacementHelper.ReplaceAppearance(tr, db, definitionId, null, AttributeDefinitions(), () => BuiltInGeometry(db));

        OperationResult<Database> opened = SideDatabaseHelper.Open(source.DrawingPath);

        if (!opened.IsSuccess)
            return OperationResult<bool>.Fail(opened.Message, opened.Exception);

        using Database sourceDb = opened.Result;

        OperationResult<SourceBlockDto> read;

        using (Transaction sourceTr = sourceDb.TransactionManager.StartTransaction())
        {
            read = BlockHelper.ReadBlock(sourceTr, sourceDb, source.BlockName, source.Handle);
            sourceTr.Commit();
        }

        if (!read.IsSuccess)
            return OperationResult<bool>.Fail(read.Message, read.Exception);

        var conflicts = LightningProtectorBlockService.FindConflictingTags(read.Result.AttributeTags);

        if (conflicts.Count > 0)
            return OperationResult<bool>.Fail(
                $"the block \"{read.Result.Name}\" has attributes of the application ({string.Join(", ", conflicts)}); remove them from the block and save its drawing");

        return BlockReplacementHelper.ReplaceAppearance(tr, db, definitionId, read.Result, AttributeDefinitions(), () => BuiltInGeometry(db));
    }

    private static List<Entity> BuiltInGeometry(Database db)
    {
        var d = CrossLineLength / 2 * Math.Cos(Math.PI / 4);

        List<Entity> geometry =
        [
            new Circle(Point3d.Origin, Vector3d.ZAxis, CircleRadius),

            new Line(new Point3d(-d, -d, 0), new Point3d(d, d, 0)),
            new Line(new Point3d(-d, d, 0), new Point3d(d, -d, 0)),
        ];

        foreach (Entity e in geometry)
        {
            e.SetDatabaseDefaults(db);
            e.Layer = LayerConstants.DefaultLayerName;
            LayerHelper.SetByLayer(e);
        }

        return geometry;
    }

    // The application's attributes, stacked to the right of the center in the order of the built-in definition.
    private static List<AttributeDefinitionDto> AttributeDefinitions() =>
    [
        AtRow(1, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.Number, Prompt = "Number", Invisible = true }),
        AtRow(0, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.Name, Prompt = "Name", LockPosition = false }),
        AtRow(-1, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.HeightM, Prompt = "Height, m", LockPosition = false }),
        AtRow(-2, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.BaseHeightM, Prompt = "Base height, m", LockPosition = false }),
        AtRow(-3, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.Title, Prompt = "Title", Invisible = true }),
        AtRow(-4, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.Type, Prompt = "Type", Invisible = true }),
        AtRow(-5, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.Description, Prompt = "Description", Invisible = true }),
        AtRow(-6, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.IsActive, Prompt = "Is active", Invisible = true, DefaultValue = "true" }),
        AtRow(-7, new AttributeDefinitionDto
            { Tag = LightningProtectorAttributes.DbIdentifier, Prompt = "Database identifier", Invisible = true }),
    ];

    private static AttributeDefinitionDto AtRow(int row, AttributeDefinitionDto attribute)
    {
        attribute.Position = new Point3d(TextOffsetX, row * LineSpacing, 0);
        attribute.Height = TextHeight;
        attribute.Justify = AttachmentPoint.MiddleLeft;

        return attribute;
    }
}
