using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaEntryDto
{
    public ObjectId Id { get; set; }
    public string Handle { get; set; } = string.Empty;
    public string AreaId { get; set; } = string.Empty;
    public ProtectionAreaKind Kind { get; set; }
    public List<(string Handle, int Number)> Protectors { get; set; } = [];
    public double HxM { get; set; }
    public LightningProtectionReliability Reliability { get; set; }
    public CalculationMethod Method { get; set; }
    public bool IsLabel { get; set; }
}
