using System.Collections.Generic;
using LP.Core.Enums;

namespace LP.Core.Models.ProtectionAreas
{
    public class ProtectionAreaListEntry
    {
        public string Id { get; set; }
        public string Handle { get; set; }
        public CalculationMethod Method { get; set; }
        public ProtectionAreaKind Kind { get; set; }
        public LightningProtectionReliability Reliability { get; set; }
        public double HxM { get; set; }
        public List<ProtectionAreaProtectorEntry> Protectors { get; set; } = new List<ProtectionAreaProtectorEntry>();
    }
}
