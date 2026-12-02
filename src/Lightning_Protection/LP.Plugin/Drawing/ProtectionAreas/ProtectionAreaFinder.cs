using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Locates protection area entities (areas and their labels) in model space by the protectors they belong to.</summary>
public static class ProtectionAreaFinder
{
    /// <summary>Returns the single-rod areas of the protector.</summary>
    public static List<ProtectionAreaReferenceDto> FindByProtector(Transaction tr, Database db, ObjectId protectorId)
    {
        var handle = protectorId.Handle.ToString();

        return Find(tr, db, ProtectionAreaKind.SingleRod, a => a.ProtectorHandle == handle);
    }

    /// <summary>Returns the wire areas spanned between the two protectors, in either order.</summary>
    public static List<ProtectionAreaReferenceDto> FindBySpan(Transaction tr, Database db, ObjectId protectorId1, ObjectId protectorId2)
    {
        var handle1 = protectorId1.Handle.ToString();
        var handle2 = protectorId2.Handle.ToString();

        return Find(tr, db, ProtectionAreaKind.SingleWire, a =>
            (a.ProtectorHandle == handle1 && a.SecondProtectorHandle == handle2)
            || (a.ProtectorHandle == handle2 && a.SecondProtectorHandle == handle1));
    }

    private static List<ProtectionAreaReferenceDto> Find(Transaction tr, Database db, ProtectionAreaKind kind,
        Func<ProtectionAreaReferenceDto, bool> match)
    {
        BlockTableRecord modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForRead);
        var areas = new List<ProtectionAreaReferenceDto>();

        foreach (ObjectId id in modelSpace)
        {
            Entity entity = (Entity)tr.GetObject(id, OpenMode.ForRead);

            if (!string.Equals(entity.Layer, LayerConstants.ProtectionAreas, StringComparison.OrdinalIgnoreCase))
                continue;

            var area = ProtectionAreaXData.Read(entity, kind);

            if (area is not null && match(area))
                areas.Add(area);
        }

        return areas;
    }
}
