using LP.Core.Enums;

namespace LP.Core.Models.ProtectionAreas
{
    public class SingleRodProtectionAreaBuildDto
    {
        public int Number { get; set; }
        public double HxM { get; set; }
        public LightningProtectionReliability Reliability { get; set; }
        public CalculationMethod Method { get; set; }
        public bool RemoveExisting { get; set; }
    }
}
