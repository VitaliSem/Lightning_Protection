using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Acad;

public static class BlockAttributeHelper
{
    public static AttributeDefinition NewAttributeDefinition(Database db, AttributeDefinitionDto attribute)
    {
        var tag = attribute.Tag;

        if (string.IsNullOrWhiteSpace(tag) || tag.Contains(' ') || tag.Contains('!'))
            throw new ArgumentException("The tag must not be empty or contain spaces or '!'.", nameof(attribute));

        var ad = new AttributeDefinition();

        ad.SetDatabaseDefaults(db);

        ad.Tag = tag.ToUpperInvariant();
        ad.Prompt = attribute.Prompt;
        ad.TextString = attribute.DefaultValue;
        ad.Position = attribute.Position;
        ad.Height = attribute.Height;
        ad.Invisible = attribute.Invisible;
        ad.Constant = attribute.Constant;
        ad.LockPositionInBlock = attribute.LockPosition;

        if (attribute.Justify == AttachmentPoint.BaseLeft) return ad;

        ad.Justify = attribute.Justify;
        ad.AlignmentPoint = attribute.Position;
        ad.AdjustAlignment(db);

        return ad;
    }

    /// <summary>Creates an attribute definition on layer 0 with ByLayer properties, so it takes the look of its reference's layer.</summary>
    public static AttributeDefinition NewByLayerAttributeDefinition(Database db, AttributeDefinitionDto attribute)
    {
        var ad = NewAttributeDefinition(db, attribute);

        ad.Layer = LayerConstants.DefaultLayerName;
        LayerHelper.SetByLayer(ad);

        return ad;
    }

    /// <summary>Creates the attribute references of a new block reference from its block definition.</summary>
    public static void AddAttributeReferences(Transaction tr, BlockReference br, BlockInsertDto insert)
    {
        var db = br.Database;
        var values = insert.AttributeValues;
        var annotationScale = insert.AnnotationScale;

        var btr = (BlockTableRecord)tr.GetObject(insert.BlockId, OpenMode.ForRead);

        if (!btr.HasAttributeDefinitions)
            return;

        foreach (ObjectId id in btr)
        {
            if (tr.GetObject(id, OpenMode.ForRead) is not AttributeDefinition ad || ad.Constant)
                continue;

            AddAttributeReference(tr, db, br, ad, TryGetIgnoreCase(values, ad.Tag, out var value) ? value ?? "" : ad.TextString, annotationScale);
        }
    }

    /// <summary>Synchronises the attribute references of a block reference with its definition, keeping their values.</summary>
    public static bool SyncAttributeReferences(Transaction tr, BlockReference br)
    {
        var db = br.Database;
        var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
        var definitions = new List<AttributeDefinition>();

        foreach (ObjectId id in btr)
        {
            if (tr.GetObject(id, OpenMode.ForRead) is AttributeDefinition ad && !ad.Constant)
                definitions.Add(ad);
        }

        var definedTags = new HashSet<string>(definitions.Select(ad => ad.Tag), StringComparer.OrdinalIgnoreCase);
        var presentTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var changed = false;

        foreach (ObjectId attId in br.AttributeCollection)
        {
            if (attId.IsErased || tr.GetObject(attId, OpenMode.ForRead) is not AttributeReference ar)
                continue;

            if (definedTags.Contains(ar.Tag) && presentTags.Add(ar.Tag))
                continue;

            tr.GetObject(attId, OpenMode.ForWrite, false, true).Erase();
            changed = true;
        }

        var annotationScale = ScaleHelper.GetObjectScales(db, br).FirstOrDefault();

        foreach (AttributeDefinition ad in definitions.Where(ad => !presentTags.Contains(ad.Tag)))
        {
            AddAttributeReference(tr, db, br, ad, ad.TextString, annotationScale);
            changed = true;
        }

        return changed;
    }

    private static void AddAttributeReference(Transaction tr, Database db, BlockReference br, AttributeDefinition ad, string value, string? annotationScale)
    {
        var ar = new AttributeReference();

        ar.SetAttributeFromBlock(ad, br.BlockTransform);

        if (string.Equals(ad.Layer, LayerConstants.DefaultLayerName, StringComparison.OrdinalIgnoreCase))
            ar.LayerId = br.LayerId;

        ar.Position = ad.Position.TransformBy(br.BlockTransform);
        ar.TextString = value;

        if (ar.IsMTextAttribute)
            ar.UpdateMTextAttribute();
        else if (ar.Justify != AttachmentPoint.BaseLeft)
            ar.AdjustAlignment(db);

        br.AttributeCollection.AppendAttribute(ar);
        tr.AddNewlyCreatedDBObject(ar, true);

        if (annotationScale is not null && ar.Annotative == AnnotativeStates.True)
            ScaleHelper.SetSingleObjectScale(db, ar, annotationScale);
    }

    public static Dictionary<string, string> GetAttributeValues(Transaction tr, BlockReference br)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (ObjectId attId in br.AttributeCollection)
        {
            if (!attId.IsErased && tr.GetObject(attId, OpenMode.ForRead) is AttributeReference ar)
                result[ar.Tag] = ar.TextString;
        }

        return result;
    }

    /// <summary>Writes the values into the matching attribute references of a block reference, keeping their placement.</summary>
    public static void SetAttributeValues(Transaction tr, BlockReference br, IDictionary<string, string> values)
    {
        var db = br.Database;

        foreach (ObjectId attId in br.AttributeCollection)
        {
            if (attId.IsErased || tr.GetObject(attId, OpenMode.ForRead) is not AttributeReference ar)
                continue;

            if (!TryGetIgnoreCase(values, ar.Tag, out var value))
                continue;

            ar.UpgradeOpen();
            ar.TextString = value ?? "";

            if (ar.IsMTextAttribute)
                ar.UpdateMTextAttribute();
            else if (ar.Justify != AttachmentPoint.BaseLeft)
                ar.AdjustAlignment(db);
        }
    }

    /// <summary>Gives every attribute definition of a block and every attribute reference of its insertions a text style, keeping their text and placement.</summary>
    public static void SetTextStyle(Transaction tr, Database db, ObjectId blockId, ObjectId textStyleId)
    {
        var btr = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);

        foreach (ObjectId id in btr)
        {
            if (tr.GetObject(id, OpenMode.ForRead) is AttributeDefinition ad && ad.TextStyleId != textStyleId)
            {
                tr.GetObject(id, OpenMode.ForWrite, false, true);
                ad.TextStyleId = textStyleId;

                if (ad.IsMTextAttributeDefinition)
                    ad.UpdateMTextAttributeDefinition();
                else if (ad.Justify != AttachmentPoint.BaseLeft)
                    ad.AdjustAlignment(db);
            }
        }

        foreach (ObjectId refId in btr.GetBlockReferenceIds(true, false))
        {
            var br = (BlockReference)tr.GetObject(refId, OpenMode.ForRead);

            foreach (ObjectId attId in br.AttributeCollection)
            {
                if (attId.IsErased || tr.GetObject(attId, OpenMode.ForRead) is not AttributeReference ar || ar.TextStyleId == textStyleId)
                    continue;

                tr.GetObject(attId, OpenMode.ForWrite, false, true);
                ar.TextStyleId = textStyleId;

                if (ar.IsMTextAttribute)
                    ar.UpdateMTextAttribute();
                else if (ar.Justify != AttachmentPoint.BaseLeft)
                    ar.AdjustAlignment(db);
            }
        }
    }

    /// <summary>Moves the attribute references of a block reference to a layer, all with ByLayer properties.</summary>
    public static void MoveAttributesToLayer(Transaction tr, BlockReference br, ObjectId layerId)
    {
        foreach (ObjectId attId in br.AttributeCollection)
        {
            if (!attId.IsErased && tr.GetObject(attId, OpenMode.ForRead) is AttributeReference ar)
                LayerHelper.MoveToLayer(ar, layerId);
        }
    }

    private static bool TryGetIgnoreCase(IDictionary<string, string>? dict, string key, out string? value)
    {
        value = null;

        if (dict is null)
            return false;

        foreach (var kv in dict)
        {
            if (!string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) continue;

            value = kv.Value;

            return true;
        }

        return false;
    }
}
