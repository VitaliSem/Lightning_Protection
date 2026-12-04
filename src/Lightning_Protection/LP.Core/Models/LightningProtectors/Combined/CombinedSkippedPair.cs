namespace LP.Core.Models.LightningProtectors.Combined
{
    public class CombinedSkippedPair
    {
        public int Index1 { get; }
        public int Index2 { get; }
        public bool IsBeyondLmax { get; }
        public string Message { get; }

        public CombinedSkippedPair(int index1, int index2, bool isBeyondLmax, string message)
        {
            Index1 = index1;
            Index2 = index2;
            IsBeyondLmax = isBeyondLmax;
            Message = message;
        }
    }
}
