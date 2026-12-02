using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaReferenceDto
{
    public ObjectId Id { get; set; }
    public string ProtectorHandle { get; set; } = string.Empty;
    public string? SecondProtectorHandle { get; set; }
    public ProtectionAreaKind Kind { get; set; }
    public double HxM { get; set; }
    public string Reliability { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public bool IsLabel { get; set; }
}
