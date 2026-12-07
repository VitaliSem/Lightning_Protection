using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Locates protection area entities (areas and their labels) in model space by the protectors they belong to.</summary>
public static class ProtectionAreaFinder
{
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

    private static List<ProtectionAreaReferenceDto> Find(Transaction tr, Database db, ProtectionAreaKind kind,
        Func<ProtectionAreaReferenceDto, bool> match)
    {
        var modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForRead);
        var areas = new List<ProtectionAreaReferenceDto>();

        foreach (ObjectId id in modelSpace)
        {
            var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);

            if (!string.Equals(entity.Layer, LayerConstants.ProtectionAreas, StringComparison.OrdinalIgnoreCase))
                continue;

            var area = ProtectionAreaXData.Read(entity, kind);

            if (area is not null && match(area))
                areas.Add(area);
        }

        return areas;
    }
}
