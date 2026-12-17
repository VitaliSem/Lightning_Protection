using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Acad;

public static class BlockReplacementHelper
{
    /// <summary>Replaces the look of a block definition in place with a source block or its default look, keeping its references and their attribute values.</summary>
    public static OperationResult<bool> ReplaceAppearance(
        Transaction tr,
        Database db,
        ObjectId definitionId,
        SourceBlockDto? sourceBlock,
        IReadOnlyList<AttributeDefinitionDto> attributes,
        Func<List<Entity>> defaultGeometry)
    {
        var btr = (BlockTableRecord)tr.GetObject(definitionId, OpenMode.ForWrite);

        var keptTags = new HashSet<string>(attributes.Select(a => a.Tag), StringComparer.OrdinalIgnoreCase);
        var presentTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var toErase = new List<ObjectId>();

        foreach (ObjectId id in btr)
        {
            if (tr.GetObject(id, OpenMode.ForRead) is AttributeDefinition ad && keptTags.Contains(ad.Tag) && presentTags.Add(ad.Tag))
                continue;

            toErase.Add(id);
        }

        foreach (ObjectId id in toErase)
            tr.GetObject(id, OpenMode.ForWrite).Erase();

        var added = new List<Entity>(attributes
            .Where(a => !presentTags.Contains(a.Tag))
            .Select(a => BlockAttributeHelper.NewByLayerAttributeDefinition(db, a)));

        if (sourceBlock is null)
            added.AddRange(defaultGeometry());

        foreach (Entity e in added)
        {
            btr.AppendEntity(e);
            tr.AddNewlyCreatedDBObject(e, true);
        }

        var newAttributes = added.OfType<AttributeDefinition>().ToList();

        if (sourceBlock is not null && sourceBlock.EntityIds.Count > 0)
            newAttributes.AddRange(CloneSource(tr, db, sourceBlock, definitionId));

        MakeAnnotative(db, newAttributes);
        SyncReferences(tr, btr);

        return OperationResult<bool>.Ok(true);
    }

    /// <summary>Copies the source entities into the definition and returns the copied attribute definitions.</summary>
    private static List<AttributeDefinition> CloneSource(Transaction tr, Database db, SourceBlockDto sourceBlock, ObjectId definitionId)
    {
        ObjectIdCollection sourceIds = sourceBlock.EntityIds;
        Point3d sourceOrigin = sourceBlock.Origin;
        Database sourceDb = sourceIds[0].Database;

        var mapping = new IdMapping();

        if (sourceDb == db)
            db.DeepCloneObjects(sourceIds, definitionId, mapping, false);
        else
            sourceDb.WblockCloneObjects(sourceIds, definitionId, mapping, DuplicateRecordCloning.Ignore, false);

        Matrix3d move = Matrix3d.Displacement(Point3d.Origin - sourceOrigin);

        var sourceSet = new HashSet<ObjectId>(sourceIds.Cast<ObjectId>());
        var attributes = new List<AttributeDefinition>();

        foreach (IdPair pair in mapping)
        {
            if (!pair.IsCloned || !pair.IsPrimary || !sourceSet.Contains(pair.Key))
                continue;

            if (tr.GetObject(pair.Value, OpenMode.ForWrite) is not Entity e)
                continue;

            if (sourceOrigin != Point3d.Origin)
                e.TransformBy(move);

            if (e is AttributeDefinition ad)
                attributes.Add(ad);
        }

        return attributes;
    }

    private static void MakeAnnotative(Database db, List<AttributeDefinition> attributes)
    {
        if (attributes.Count == 0)
            return;

        string oneToOne = ScaleHelper.EnsureOneToOneScale(db);

        ScaleHelper.RunAtScale(db, oneToOne, () =>
        {
            foreach (AttributeDefinition ad in attributes)
            {
                ad.Annotative = AnnotativeStates.True;
                ScaleHelper.SetSingleObjectScale(db, ad, oneToOne);
            }
        });
    }

    private static void SyncReferences(Transaction tr, BlockTableRecord btr)
    {
        foreach (ObjectId refId in btr.GetBlockReferenceIds(true, false))
        {
            var br = (BlockReference)tr.GetObject(refId, OpenMode.ForWrite, false, true);

            BlockAttributeHelper.SyncAttributeReferences(tr, br);
            br.RecordGraphicsModified(true);
        }
    }
}
