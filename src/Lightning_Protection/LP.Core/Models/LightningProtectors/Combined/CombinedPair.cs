using LP.Core.Models.Base;

namespace LP.Core.Models.LightningProtectors.Combined
{
    public class CombinedPair
    {
        public int Index1 { get; }
        public int Index2 { get; }
        public ProtectionArea Area { get; }

        public CombinedPair(int index1, int index2, ProtectionArea area)
        {
            Index1 = index1;
            Index2 = index2;
            Area = area;
        }
    }
}
