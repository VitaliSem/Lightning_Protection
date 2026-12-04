using Autodesk.AutoCAD.Geometry;
using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaLabelDto
{
    public Point3d Anchor { get; set; }
    public Vector3d Direction { get; set; }
    public string MethodName { get; set; } = string.Empty;
    public string ProtectorName { get; set; } = string.Empty;
    public LightningProtectionReliability Reliability { get; set; }
    public double HxM { get; set; }
    public double? RxM { get; set; }
    public double? Rx2M { get; set; }
}
