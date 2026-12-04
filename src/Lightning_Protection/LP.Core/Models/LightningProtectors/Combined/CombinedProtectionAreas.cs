using System.Collections.Generic;

namespace LP.Core.Models.LightningProtectors.Combined
{
    public class CombinedProtectionAreas
    {
        public List<CombinedPair> Pairs { get; }
        public List<CombinedSkippedPair> SkippedPairs { get; }
        public List<int> UnpairedIndices { get; }

        public CombinedProtectionAreas(List<CombinedPair> pairs, List<CombinedSkippedPair> skippedPairs,
            List<int> unpairedIndices)
        {
            Pairs = pairs;
            SkippedPairs = skippedPairs;
            UnpairedIndices = unpairedIndices;
        }
    }
}
