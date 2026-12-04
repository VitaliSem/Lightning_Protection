namespace LP.Plugin.Models.ProtectionAreas;

public class CombinedProtectionAreaResultDto
{
    public int PairCount { get; set; }
    public int OutlineCount { get; set; }
    public List<int> PairedNumbers { get; set; } = [];
    public List<int> UnpairedNumbers { get; set; } = [];
    public int BeyondLmaxCount { get; set; }
    public List<string> SkippedPairs { get; set; } = [];
    public string? Warning { get; set; }
}
