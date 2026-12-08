using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Locates protection area entities (areas and their labels) in model space by the protectors they belong to.</summary>
public static class ProtectionAreaFinder
{
    /// <summary>Counts the protection areas among the entities: one per build.</summary>
    public static int Count(IReadOnlyList<ProtectionAreaReferenceDto> links) =>
        links.Select(a => a.AreaId).Distinct().Count();

    public static int CountForProtector(Transaction tr, Database db, ObjectId protectorId) =>
        Count(FindAllByProtector(tr, db, protectorId));

    /// <summary>Returns the protection areas of the single protector.</summary>
    public static List<ProtectionAreaReferenceDto> FindByProtector(Transaction tr, Database db, ObjectId protectorId)
    {
        var handle = protectorId.Handle.ToString();

        return Find(tr, db, ProtectionAreaKind.SingleRod, a => a.ProtectorHandles[0] == handle);
    }

    /// <summary>Returns the protection areas of the given kind spanned between the two protectors.</summary>
    public static List<ProtectionAreaReferenceDto> FindBySpan(Transaction tr, Database db, ObjectId protectorId1, ObjectId protectorId2,
        ProtectionAreaKind kind)
    {
        var handle1 = protectorId1.Handle.ToString();
        var handle2 = protectorId2.Handle.ToString();

        return Find(tr, db, kind, a =>
            (a.ProtectorHandles[0] == handle1 && a.ProtectorHandles[1] == handle2)
            || (a.ProtectorHandles[0] == handle2 && a.ProtectorHandles[1] == handle1));
    }

    /// <summary>Returns the combined protection areas linked to exactly these protectors, in any order.</summary>
    public static List<ProtectionAreaReferenceDto> FindCombined(Transaction tr, Database db, IEnumerable<ObjectId> protectorIds)
    {
        var handles = new HashSet<string>(protectorIds.Select(id => id.Handle.ToString()));

        return Find(tr, db, ProtectionAreaKind.Combined, a => handles.SetEquals(a.ProtectorHandles));
    }

    /// <summary>Returns the protection area entities of any kind the protector takes part in, labels included.</summary>
    public static List<ProtectionAreaReferenceDto> FindAllByProtector(Transaction tr, Database db, ObjectId protectorId)
    {
        var handle = protectorId.Handle.ToString();

        return GetAreaLayerEntities(tr, db)
            .Select(entity => ProtectionAreaXData.Read(entity))
            .OfType<ProtectionAreaReferenceDto>()
            .Where(a => a.ProtectorHandles.Contains(handle))
            .ToList();
    }

    /// <summary>Returns every protection area entity of any kind that carries the identifier of its build.</summary>
    public static List<ProtectionAreaEntryDto> FindAll(Transaction tr, Database db) =>
        GetAreaLayerEntities(tr, db)
            .Select(ProtectionAreaXData.ReadEntry)
            .OfType<ProtectionAreaEntryDto>()
            .ToList();

    private static List<ProtectionAreaReferenceDto> Find(Transaction tr, Database db, ProtectionAreaKind kind,
        Func<ProtectionAreaReferenceDto, bool> match) =>
        GetAreaLayerEntities(tr, db)
            .Select(entity => ProtectionAreaXData.Read(entity, kind))
            .OfType<ProtectionAreaReferenceDto>()
            .Where(match)
            .ToList();

    private static IEnumerable<Entity> GetAreaLayerEntities(Transaction tr, Database db)
    {
        var modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForRead);

        foreach (ObjectId id in modelSpace)
        {
            var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);

            if (string.Equals(entity.Layer, LayerConstants.ProtectionAreas, StringComparison.OrdinalIgnoreCase))
                yield return entity;
        }
    }
}
