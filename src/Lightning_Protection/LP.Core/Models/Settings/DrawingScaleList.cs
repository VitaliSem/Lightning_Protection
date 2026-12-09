using System.Collections.Generic;

namespace LP.Core.Models.Settings
{
    public class DrawingScaleList
    {
        public List<string> Names { get; set; } = new List<string>();
        public string Current { get; set; }
    }
}
