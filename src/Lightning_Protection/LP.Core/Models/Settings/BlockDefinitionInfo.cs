using System.Collections.Generic;

namespace LP.Core.Models.Settings
{
    public class BlockDefinitionInfo
    {
        public string Name { get; set; }
        public string Handle { get; set; }
        public IReadOnlyList<string> AttributeTags { get; set; } = new string[0];
    }
}
