using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public class SingleRodProtectionAreaDto
{
    public int Number { get; set; }
    public double HxM { get; set; }
    public LightningProtectionReliability Reliability { get; set; }
    public CalculationMethod Method { get; set; }
    public bool RemoveExisting { get; set; }
}
