using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using LP.Core.Helpers;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Acad;

public static class BlockHelper
{
    /// <summary>Returns the id of a block definition found by its handle when it still has the given name, otherwise by the name.</summary>
    public static ObjectId GetBlockId(Transaction tr, Database db, string blockName, string? handle = null)
    {
        if (HandleHelper.TryParse(handle, out var value)
            && db.TryGetObjectId(new Handle(value), out ObjectId id)
            && !id.IsErased
            && tr.GetObject(id, OpenMode.ForRead) is BlockTableRecord btr
            && string.Equals(btr.Name, blockName, StringComparison.OrdinalIgnoreCase))
            return id;

        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

        return bt.Has(blockName) ? bt[blockName] : ObjectId.Null;
    }

    /// <summary>Reads the entities, origin and attribute tags of a block definition found by its handle or name.</summary>
    public static OperationResult<SourceBlockDto> ReadBlock(Transaction tr, Database db, string blockName, string handle)
    {
        ObjectId blockId = GetBlockId(tr, db, blockName, handle);

        if (blockId.IsNull)
            return OperationResult<SourceBlockDto>.Fail($"the block \"{blockName}\" was not found in the drawing \"{db.Filename}\"");

        var btr = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);
        var block = new SourceBlockDto { Name = btr.Name, Origin = btr.Origin, AttributeTags = GetAttributeTags(tr, btr) };

        foreach (ObjectId id in btr)
            block.EntityIds.Add(id);

        return OperationResult<SourceBlockDto>.Ok(block);
    }

    /// <summary>Returns the user block definitions of a drawing with their handles and attribute tags.</summary>
    public static List<BlockDefinitionInfo> GetDefinitions(Transaction tr, Database db)
    {
        var result = new List<BlockDefinitionInfo>();
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

        foreach (ObjectId btrId in bt)
        {
            var btr = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);

            if (btr.IsLayout || btr.IsAnonymous || btr.IsFromExternalReference || btr.IsDependent)
                continue;

            result.Add(new BlockDefinitionInfo
            {
                Name = btr.Name,
                Handle = btr.Handle.ToString(),
                AttributeTags = GetAttributeTags(tr, btr),
            });
        }

        return result.OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Finds all references to a block in model space and layouts.</summary>
    public static List<ObjectId> FindBlockReferences(Transaction tr, Database db, string blockName)
    {
        var result = new List<ObjectId>();

        RXClass refClass = RXObject.GetClass(typeof(BlockReference));

        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

        foreach (var btrId in bt)
        {
            var space = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);

            if (!space.IsLayout)
                continue;

            foreach (ObjectId entId in space)
            {
                if (!entId.ObjectClass.IsDerivedFrom(refClass))
                    continue;

                var br = (BlockReference)tr.GetObject(entId, OpenMode.ForRead);

                if (string.Equals(GetEffectiveBlockName(tr, br), blockName, StringComparison.OrdinalIgnoreCase))
                    result.Add(entId);
            }
        }

        return result;
    }

    /// <summary>Returns an existing block definition or creates it from the given entities.</summary>
    public static ObjectId EnsureBlock(Transaction tr, Database db, BlockDefinitionDto block)
    {
        SymbolUtilityServices.ValidateSymbolName(block.Name, false);

        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

        if (bt.Has(block.Name))
        {
            foreach (Entity e in block.Entities)
                e.Dispose();

            return bt[block.Name];
        }

        var btr = new BlockTableRecord { Name = block.Name, Origin = block.Origin };

        if (block.Description is not null)
            btr.Comments = block.Description;

        if (block.Annotative)
        {
            btr.BlockScaling = BlockScaling.Uniform;
            btr.Annotative = AnnotativeStates.True;
        }

        bt.UpgradeOpen();
        ObjectId btrId = bt.Add(btr);
        tr.AddNewlyCreatedDBObject(btr, true);

        if (!block.Annotative)
        {
            AppendEntities(tr, btr, block.Entities);
            return btrId;
        }

        string oneToOne = ScaleHelper.EnsureOneToOneScale(db);

        ScaleHelper.RunAtScale(db, oneToOne, () =>
        {
            AppendEntities(tr, btr, block.Entities);

            foreach (var ent in block.Entities)
            {
                if (ent is not AttributeDefinition) continue;

                ent.Annotative = AnnotativeStates.True;
                ScaleHelper.SetSingleObjectScale(db, ent, oneToOne);
            }
        });

        return btrId;
    }

    /// <summary>Renames a block definition; fails when another definition already has the new name.</summary>
    public static void Rename(Transaction tr, Database db, ObjectId btrId, string newName)
    {
        SymbolUtilityServices.ValidateSymbolName(newName, false);

        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

        if (bt.Has(newName) && bt[newName] != btrId)
            throw new InvalidOperationException($"The block \"{newName}\" already exists in the drawing.");

        ((BlockTableRecord)tr.GetObject(btrId, OpenMode.ForWrite)).Name = newName;
    }

    /// <summary>Inserts an annotative block reference sized by a single annotation scale.</summary>
    public static BlockReference InsertAnnotativeBlock(Transaction tr, Database db, BlockInsertDto insert)
    {
        if (!IsBlockAnnotative(tr, insert.BlockId))
            throw new InvalidOperationException("The block is not annotative.");

        insert.Scale = 1.0;
        insert.AnnotationScale ??= db.Cannoscale.Name;

        return InsertBlock(tr, db, insert);
    }

    /// <summary>Inserts a block reference together with its attribute references.</summary>
    private static BlockReference InsertBlock(Transaction tr, Database db, BlockInsertDto insert)
    {
        var br = new BlockReference(insert.Position, insert.BlockId);

        br.SetDatabaseDefaults(db);
        br.ScaleFactors = new Scale3d(insert.Scale);
        br.Rotation = insert.Rotation;

        if (insert.Layer is not null)
            br.Layer = insert.Layer;

        ObjectId target = insert.SpaceId.IsNull ? SymbolUtilityServices.GetBlockModelSpaceId(db) : insert.SpaceId;

        var space = (BlockTableRecord)tr.GetObject(target, OpenMode.ForWrite);

        space.AppendEntity(br);
        tr.AddNewlyCreatedDBObject(br, true);

        if (insert.AnnotationScale is not null)
            ScaleHelper.SetSingleObjectScale(db, br, insert.AnnotationScale);

        BlockAttributeHelper.AddAttributeReferences(tr, br, insert);

        return br;
    }

    private static bool IsBlockAnnotative(Transaction tr, ObjectId btrId) =>
        ((BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead)).Annotative == AnnotativeStates.True;

    private static string GetEffectiveBlockName(Transaction tr, BlockReference br)
    {
        ObjectId id = br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord;

        return ((BlockTableRecord)tr.GetObject(id, OpenMode.ForRead)).Name;
    }

    private static List<string> GetAttributeTags(Transaction tr, BlockTableRecord btr)
    {
        var tags = new List<string>();

        if (!btr.HasAttributeDefinitions)
            return tags;

        foreach (ObjectId id in btr)
        {
            if (tr.GetObject(id, OpenMode.ForRead) is AttributeDefinition ad)
                tags.Add(ad.Tag);
        }

        return tags;
    }

    private static void AppendEntities(Transaction tr, BlockTableRecord btr, IEnumerable<Entity> entities)
    {
        foreach (var ent in entities)
        {
            btr.AppendEntity(ent);
            tr.AddNewlyCreatedDBObject(ent, true);
        }
    }
}
