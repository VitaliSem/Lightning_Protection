using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Core.Services;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Converts ProtectionArea into AutoCAD entities: separate circles (every point is a circle centre with a radius)
/// or one outline polyline whose arcs come from <see cref="ProtectionOutlineService"/>.
/// </summary>
public static class ProtectionAreaDrawer
{
    /// <summary>
    /// Returns new, not yet appended entities. The area is in metres; every coordinate and radius is scaled into drawing units.
    /// </summary>
    public static OperationResult<List<Entity>> ToEntities(ProtectionArea area, double metersToDrawingUnits)
    {
        if (area?.Points is not { Count: > 0 } points)
            return OperationResult<List<Entity>>.Fail("The protection area has no points.");

        if (points.Count < 3 && points.All(p => p.Radius.HasValue))
        {
            if (points.Any(p => p.Radius is not > 0))
                return OperationResult<List<Entity>>.Fail("A circular protection area needs a positive radius.");

            var circles = points
                .Select(p => (Entity)new Circle(ToPoint3d(p.Point, metersToDrawingUnits), Vector3d.ZAxis,
                    p.Radius!.Value * metersToDrawingUnits))
                .ToList();

            return OperationResult<List<Entity>>.Ok(circles);
        }

        var vertices = ProtectionOutlineService.ToVertices(area);

        if (!vertices.IsSuccess)
            return OperationResult<List<Entity>>.Fail(vertices.Message, vertices.Exception);

        Polyline outline = new();

        for (var i = 0; i < vertices.Result.Count; i++)
        {
            var point = vertices.Result[i].Point;

            outline.AddVertexAt(i, new Point2d(point.X * metersToDrawingUnits, point.Y * metersToDrawingUnits),
                vertices.Result[i].Bulge, 0, 0);
        }

        outline.Closed = points[points.Count - 1].IsLastPoint;

        return OperationResult<List<Entity>>.Ok([outline]);
    }

    public static Point3d ToPoint3d(Point3D point, double metersToDrawingUnits) =>
        new(point.X * metersToDrawingUnits, point.Y * metersToDrawingUnits, point.Z * metersToDrawingUnits);
}
