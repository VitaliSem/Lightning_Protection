using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaCreateDto
{
    public ProtectionAreaLayersDto Layers { get; set; } = null!;
    public List<Entity> Entities { get; set; } = [];
    public MText Label { get; set; } = null!;
    public TypedValue[] XData { get; set; } = [];
}
