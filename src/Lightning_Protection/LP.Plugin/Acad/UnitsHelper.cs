using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Acad;

public static class UnitsHelper
{
    /// <summary>Returns the factor that converts metres into the drawing's insertion units; a unitless drawing is taken as metres.</summary>
    public static double GetMetersToDrawingUnits(Database db, out bool isUnitless)
    {
        isUnitless = db.Insunits == UnitsValue.Undefined;

        return isUnitless ? 1.0 : UnitsConverter.GetConversionFactor(UnitsValue.Meters, db.Insunits);
    }
}
