using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;

namespace LP.Plugin.Acad;

public static class UnitsHelper
{
    /// <summary>Returns how many drawing units make one metre (from the insertion units); a unitless drawing is taken as metres.</summary>
    public static double GetUnitsPerMeter(Database db, out bool isUnitless)
    {
        isUnitless = db.Insunits == UnitsValue.Undefined;

        return isUnitless ? 1.0 : UnitsConverter.GetConversionFactor(UnitsValue.Meters, db.Insunits);
    }

    public static Point3D ToMeters(Point3d point, double unitsPerMeter) =>
        new(point.X / unitsPerMeter, point.Y / unitsPerMeter, point.Z / unitsPerMeter);
}
