using LP.Core.Enums;

namespace LP.Core.Models.ProtectionAreas
{
    public class SingleWireProtectionAreaBuildDto
    {
        public int Number1 { get; set; }
        public int Number2 { get; set; }
        public double HxM { get; set; }
        public LightningProtectionReliability Reliability { get; set; }
        public CalculationMethod Method { get; set; }
        public bool RemoveExisting { get; set; }
    }
}
