using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
using LP.Core.Services;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Converts ProtectionArea into AutoCAD entities: one circle or polyline per outline.</summary>
public static class ProtectionAreaDrawer
{
    /// <summary>
    /// Returns new, not yet appended entities, one per outline of the area. The area is in metres; every coordinate
    /// and radius is scaled into drawing units.
    /// </summary>
    public static OperationResult<List<Entity>> ToEntities(ProtectionArea area, double unitsPerMeter)
    {
        if (area?.Points is not { Count: > 0 })
            return OperationResult<List<Entity>>.Fail("The protection area has no points.");

        var entities = new List<Entity>();

        foreach (var outline in ProtectionOutlineService.GetOutlines(area))
        {
            var entity = ToEntity(outline, unitsPerMeter);

            if (!entity.IsSuccess)
            {
                entities.ForEach(e => e.Dispose());
                return OperationResult<List<Entity>>.Fail(entity.Message, entity.Exception);
            }

            entities.Add(entity.Result);
        }

        return OperationResult<List<Entity>>.Ok(entities);
    }

    private static OperationResult<Entity> ToEntity(ProtectionArea outline, double unitsPerMeter)
    {
        var points = outline.Points;

        if (points.Count == 1)
        {
            if (points[0].Radius is not > 0)
                return OperationResult<Entity>.Fail("A circular protection area needs a positive radius.");

            return OperationResult<Entity>.Ok(new Circle(ToPoint3d(points[0].Point, unitsPerMeter), Vector3d.ZAxis,
                points[0].Radius!.Value * unitsPerMeter));
        }

        var vertices = ProtectionOutlineService.ToVertices(outline);

        if (!vertices.IsSuccess)
            return OperationResult<Entity>.Fail(vertices.Message, vertices.Exception);

        Polyline polyline = new();

        for (var i = 0; i < vertices.Result.Count; i++)
        {
            var point = vertices.Result[i].Point;

            polyline.AddVertexAt(i, new Point2d(point.X * unitsPerMeter, point.Y * unitsPerMeter),
                vertices.Result[i].Bulge, 0, 0);
        }

        polyline.Closed = points[points.Count - 1].IsLastPoint;

        return OperationResult<Entity>.Ok(polyline);
    }

    public static Point3d ToPoint3d(Point3D point, double unitsPerMeter) =>
        new(point.X * unitsPerMeter, point.Y * unitsPerMeter, point.Z * unitsPerMeter);
}
