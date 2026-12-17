using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace LP.Plugin.Models.Blocks;

public class SourceBlockDto
{
    public string Name { get; set; } = string.Empty;
    public Point3d Origin { get; set; } = Point3d.Origin;
    public ObjectIdCollection EntityIds { get; set; } = new();
    public List<string> AttributeTags { get; set; } = [];
}
