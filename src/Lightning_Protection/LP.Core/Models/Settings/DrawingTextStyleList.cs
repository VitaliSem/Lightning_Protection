using System.Collections.Generic;

namespace LP.Core.Models.Settings
{
    public class DrawingTextStyleList
    {
        public List<DrawingTextStyle> Styles { get; set; } = new List<DrawingTextStyle>();
        public string Current { get; set; }
    }
}
