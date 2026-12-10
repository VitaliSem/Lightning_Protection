using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.Plugin.Acad;

public static class UnitsHelper
{
    // The insertion units offered by the Drawing settings, by their DrawingUnitOption codes.
    private static readonly Dictionary<string, UnitsValue> SupportedUnits = new(StringComparer.OrdinalIgnoreCase)
    {
        [DrawingUnitOption.MillimetersCode] = UnitsValue.Millimeters,
        [DrawingUnitOption.CentimetersCode] = UnitsValue.Centimeters,
        [DrawingUnitOption.MetersCode] = UnitsValue.Meters,
    };

    // Null when the units are not one of the supported units.
    public static string? GetUnitCode(UnitsValue units) =>
        SupportedUnits.FirstOrDefault(p => p.Value == units).Key;

    public static bool TryGetUnitsValue(string code, out UnitsValue units) =>
        SupportedUnits.TryGetValue(code ?? "", out units);

    /// <summary>Returns how many drawing units make one metre (from the insertion units); a unitless drawing is taken as metres.</summary>
    public static double GetUnitsPerMeter(Database db, out bool isUnitless)
    {
        isUnitless = db.Insunits == UnitsValue.Undefined;

        return isUnitless ? 1.0 : UnitsConverter.GetConversionFactor(UnitsValue.Meters, db.Insunits);
    }

    public static Point3D ToMeters(Point3d point, double unitsPerMeter) =>
        new(point.X / unitsPerMeter, point.Y / unitsPerMeter, point.Z / unitsPerMeter);
}
