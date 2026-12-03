using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaCreateDto
{
    public ObjectId LayerId { get; set; }
    public List<Entity> Entities { get; set; } = [];
    public MText Label { get; set; } = null!;
    public TypedValue[] XData { get; set; } = [];
}
