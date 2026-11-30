using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Models;

public class ProtectionAreaReferenceDto
{
    public ObjectId Id { get; set; }
    public string ProtectorHandle { get; set; } = string.Empty;
    public double HxM { get; set; }
    public string Reliability { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public bool IsLabel { get; set; }
}
