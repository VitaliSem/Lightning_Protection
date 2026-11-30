using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Converts an LP.Core ProtectionArea into AutoCAD entities. Only circular areas (every point is a circle centre
/// with a radius) are supported so far; outlines of combined zones are left for the double protector commands.
/// </summary>
public static class ProtectionAreaDrawer
{
    /// <summary>
    /// Returns new, not yet appended circles; centres are taken as drawing coordinates and radii in metres
    /// are scaled into drawing units.
    /// </summary>
    public static OperationResult<List<Entity>> ToEntities(ProtectionArea area, double metersToDrawingUnits)
    {
        if (area?.Points is not { Count: > 0 } points)
            return OperationResult<List<Entity>>.Fail("The protection area has no points.");

        if (points.Count > 2 || points.Any(p => p.Radius is not > 0))
            return OperationResult<List<Entity>>.Fail("Drawing protection area outlines is not supported yet.");

        List<Entity> circles = points
            .Select(p => (Entity)new Circle(new Point3d(p.Point.X, p.Point.Y, p.Point.Z), Vector3d.ZAxis,
                p.Radius!.Value * metersToDrawingUnits))
            .ToList();

        return OperationResult<List<Entity>>.Ok(circles);
    }
}
