using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Constants;
using LP.Plugin.Models;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>Locates protection area entities (areas and their labels) in model space by the protector they belong to.</summary>
public static class ProtectionAreaFinder
{
    public static List<ProtectionAreaReferenceDto> FindByProtector(Transaction tr, Database db, ObjectId protectorId)
    {
        var handle = protectorId.Handle.ToString();
        var modelSpace = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForRead);
        var areas = new List<ProtectionAreaReferenceDto>();

        foreach (ObjectId id in modelSpace)
        {
            var entity = (Entity)tr.GetObject(id, OpenMode.ForRead);

            if (!string.Equals(entity.Layer, LayerConstants.ProtectionAreas, StringComparison.OrdinalIgnoreCase))
                continue;

            ProtectionAreaReferenceDto? area = ProtectionAreaXData.Read(entity);

            if (area is not null && area.ProtectorHandle == handle)
                areas.Add(area);
        }

        return areas;
    }
}
