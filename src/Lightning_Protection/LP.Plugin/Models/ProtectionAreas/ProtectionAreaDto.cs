using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public abstract class ProtectionAreaDto
{
    public double HxM { get; set; }
    public LightningProtectionReliability Reliability { get; set; }
    public CalculationMethod Method { get; set; }
    public bool RemoveExisting { get; set; }
}
