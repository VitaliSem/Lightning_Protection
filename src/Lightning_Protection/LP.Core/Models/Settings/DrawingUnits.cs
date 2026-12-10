namespace LP.Core.Models.Settings
{
    public class DrawingUnits
    {
        // The code of a supported unit (DrawingUnitOption), null when the drawing uses another one.
        public string Current { get; set; }

        // The drawing's own name of its unit, e.g. Inches or Unitless.
        public string Name { get; set; }
    }
}
