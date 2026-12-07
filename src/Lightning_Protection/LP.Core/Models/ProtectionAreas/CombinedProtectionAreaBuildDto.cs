using System.Collections.Generic;
using LP.Core.Enums;

namespace LP.Core.Models.ProtectionAreas
{
    public class CombinedProtectionAreaBuildDto
    {
        public List<int> Numbers { get; set; } = new List<int>();
        public double HxM { get; set; }
        public LightningProtectionReliability Reliability { get; set; }
        public CalculationMethod Method { get; set; }
        public bool RemoveExisting { get; set; }
    }
}
