using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using LP.Core.Models.Base;
// Face and Vertex also exist in DatabaseServices
using AcBrep = Autodesk.AutoCAD.BoundaryRepresentation;

namespace LP.Plugin.Acad;

/// <summary>Region union of closed curves and the conversion of a region back into closed polylines.</summary>
public static class RegionHelper
{
    /// <summary>
    /// Unites the closed curves into one region, as AutoCAD UNION does. The curves are disposed; the caller disposes the
    /// returned region, which is not added to the drawing.
    /// </summary>
    public static OperationResult<Region> Union(IReadOnlyCollection<Curve> curves)
    {
        var regions = new List<Region>();

        try
        {
            DBObjectCollection input = new();

            foreach (Curve curve in curves)
                input.Add(curve);

            foreach (DBObject region in Region.CreateFromCurves(input))
                regions.Add((Region)region);

            if (regions.Count == 0)
                return OperationResult<Region>.Fail("The protection area outlines do not form any closed region.");

            Region union = regions[0];

            // BooleanOperation leaves the other region empty; it is disposed with the rest
            for (var i = 1; i < regions.Count; i++)
                union.BooleanOperation(BooleanOperationType.BoolUnite, regions[i]);

            regions.RemoveAt(0);

            return OperationResult<Region>.Ok(union);
        }
        catch (Exception ex)
        {
            return OperationResult<Region>.Fail("The protection area outlines could not be united: " + ex.Message, ex);
        }
        finally
        {
            regions.ForEach(r => r.Dispose());

            foreach (Curve curve in curves)
                curve.Dispose();
        }
    }

    /// <summary>
    /// Returns a new closed polyline for every boundary loop of the region (outer boundaries and holes), with arc
    /// segments as bulges. Fails on an edge that is neither a line nor a circular arc.
    /// </summary>
    public static OperationResult<List<Polyline>> ToPolylines(Region region)
    {
        var polylines = new List<Polyline>();

        try
        {
            using AcBrep.Brep brep = new(region);

            foreach (AcBrep.Face face in brep.Faces)
            {
                foreach (AcBrep.BoundaryLoop loop in face.Loops)
                {
                    var edges = new List<Curve3d>();

                    foreach (AcBrep.Edge edge in loop.Edges)
                        edges.Add(edge.Curve is ExternalCurve3d external ? external.NativeCurve : edge.Curve);

                    var polyline = ToPolyline(edges);

                    if (!polyline.IsSuccess)
                    {
                        polylines.ForEach(p => p.Dispose());
                        return OperationResult<List<Polyline>>.Fail(polyline.Message);
                    }

                    polylines.Add(polyline.Result);
                }
            }

            if (polylines.Count == 0)
                return OperationResult<List<Polyline>>.Fail("The united protection area has no boundary.");

            return OperationResult<List<Polyline>>.Ok(polylines);
        }
        catch (Exception ex)
        {
            polylines.ForEach(p => p.Dispose());

            return OperationResult<List<Polyline>>.Fail("The united protection area could not be converted to polylines: " + ex.Message, ex);
        }
    }

    private static OperationResult<Polyline> ToPolyline(List<Curve3d> edges)
    {
        if (edges.Count == 1 && edges[0] is CircularArc3d circle && circle.StartPoint.IsEqualTo(circle.EndPoint))
            return OperationResult<Polyline>.Ok(ToCirclePolyline(circle));

        Polyline polyline = new();
        Point3d? current = null;

        for (var i = 0; i < edges.Count; i++)
        {
            Curve3d edge = edges[i];

            if (edge is not (LineSegment3d or CircularArc3d))
            {
                polyline.Dispose();
                return OperationResult<Polyline>.Fail($"The united protection area has an unsupported boundary edge ({edge.GetType().Name}).");
            }

            Point3d start = edge.StartPoint;
            Point3d end = edge.EndPoint;

            // the first edge runs towards the second one; every other edge starts at the end of the previous one
            var isReversed = current is Point3d previousEnd
                ? end.DistanceTo(previousEnd) < start.DistanceTo(previousEnd)
                : DistanceTo(edges[(i + 1) % edges.Count], start) < DistanceTo(edges[(i + 1) % edges.Count], end);

            if (isReversed)
                (start, end) = (end, start);

            var bulge = edge is CircularArc3d arc ? GetBulge(arc) * (isReversed ? -1 : 1) : 0;

            polyline.AddVertexAt(polyline.NumberOfVertices, new Point2d(start.X, start.Y), bulge, 0, 0);
            current = end;
        }

        polyline.Closed = true;

        return OperationResult<Polyline>.Ok(polyline);
    }

    private static Polyline ToCirclePolyline(CircularArc3d circle)
    {
        Point3d start = circle.StartPoint;
        Point3d opposite = circle.Center + (circle.Center - start);
        var bulge = circle.Normal.Z < 0 ? -1.0 : 1.0;

        Polyline polyline = new();
        polyline.AddVertexAt(0, new Point2d(start.X, start.Y), bulge, 0, 0);
        polyline.AddVertexAt(1, new Point2d(opposite.X, opposite.Y), bulge, 0, 0);
        polyline.Closed = true;

        return polyline;
    }

    private static double GetBulge(CircularArc3d arc)
    {
        var bulge = Math.Tan((arc.EndAngle - arc.StartAngle) / 4);

        return arc.Normal.Z < 0 ? -bulge : bulge;
    }

    private static double DistanceTo(Curve3d edge, Point3d point) =>
        Math.Min(edge.StartPoint.DistanceTo(point), edge.EndPoint.DistanceTo(point));
}
