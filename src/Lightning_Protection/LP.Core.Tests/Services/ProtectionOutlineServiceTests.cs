using System;
using System.Collections.Generic;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Services;
using LP.Core.Services.SN_4_04_03;

namespace LP.Core.Tests.Services;

public class ProtectionOutlineServiceTests
{
    private const int Precision = 6;

    private static ProtectionArea WireOutline(double r1, double r2, double x2 = 100, double y2 = 0)
    {
        var area = new SingleWireProtectionArea(new Point3D(0, 0), r1, new Point3D(x2, y2), r2);

        return SingleWireProtectionService.GetProtectionArea(area).Result;
    }

    private static Point3D ArcMidpoint(Point3D start, Point3D end, double bulge)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;

        return new Point3D(start.X + dx / 2 + dy * bulge / 2, start.Y + dy / 2 - dx * bulge / 2);
    }

    private static double Sweep(double bulge) => 4 * Math.Atan(Math.Abs(bulge));

    [Fact]
    public void ToVertices_NullArea_ReturnsFail()
    {
        var result = ProtectionOutlineService.ToVertices(null);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void ToVertices_SinglePoint_ReturnsFail()
    {
        var area = new ProtectionArea(new List<ProtectionPoint> { new ProtectionPoint(new Point3D(0, 0), 10, isLastPoint: true) });

        var result = ProtectionOutlineService.ToVertices(area);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void ToVertices_EqualRadii_SemicircleArcsClockwise()
    {
        var result = ProtectionOutlineService.ToVertices(WireOutline(10, 10));

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Result.Count);
        Assert.Equal(0, result.Result[0].Bulge, Precision);
        Assert.Equal(-1, result.Result[1].Bulge, Precision);
        Assert.Equal(0, result.Result[2].Bulge, Precision);
        Assert.Equal(-1, result.Result[3].Bulge, Precision);
    }

    [Fact]
    public void ToVertices_UnequalRadii_ArcSweepsAddUpToFullTurn()
    {
        var result = ProtectionOutlineService.ToVertices(WireOutline(20, 10));

        Assert.True(result.IsSuccess);
        Assert.Equal(2 * Math.PI, Sweep(result.Result[1].Bulge) + Sweep(result.Result[3].Bulge), Precision);
        Assert.True(Sweep(result.Result[3].Bulge) > Math.PI);
        Assert.True(Sweep(result.Result[1].Bulge) < Math.PI);
    }

    [Fact]
    public void ToVertices_UnequalRadii_ArcMidpointsLieOnFarSidesOfCircles()
    {
        var vertices = ProtectionOutlineService.ToVertices(WireOutline(20, 10)).Result;

        var mid2 = ArcMidpoint(vertices[1].Point, vertices[2].Point, vertices[1].Bulge);
        var mid1 = ArcMidpoint(vertices[3].Point, vertices[0].Point, vertices[3].Bulge);

        Assert.Equal(110, mid2.X, Precision);
        Assert.Equal(0, mid2.Y, Precision);
        Assert.Equal(-20, mid1.X, Precision);
        Assert.Equal(0, mid1.Y, Precision);
    }

    [Fact]
    public void ToVertices_DiagonalSpan_ArcMidpointsLieOnCircles()
    {
        var vertices = ProtectionOutlineService.ToVertices(WireOutline(15, 30, x2: 60, y2: 80)).Result;

        var mid2 = ArcMidpoint(vertices[1].Point, vertices[2].Point, vertices[1].Bulge);
        var mid1 = ArcMidpoint(vertices[3].Point, vertices[0].Point, vertices[3].Bulge);

        Assert.Equal(30, GeometryService.Get2DDistance(mid2, new Point3D(60, 80)), Precision);
        Assert.Equal(15, GeometryService.Get2DDistance(mid1, new Point3D(0, 0)), Precision);
        Assert.True(GeometryService.Get2DDistance(mid2, new Point3D(0, 0)) > 100);
        Assert.True(GeometryService.Get2DDistance(mid1, new Point3D(60, 80)) > 100);
    }

    [Fact]
    public void ToVertices_ArcsOnly_BulgeAwayFromCentroid()
    {
        var points = new List<ProtectionPoint>
        {
            new ProtectionPoint(new Point3D(0, 10), radius: 20),
            new ProtectionPoint(new Point3D(-10 * Math.Sqrt(3) / 2, -5), radius: 20),
            new ProtectionPoint(new Point3D(10 * Math.Sqrt(3) / 2, -5), radius: 20, isLastPoint: true),
        };

        var result = ProtectionOutlineService.ToVertices(new ProtectionArea(points));

        Assert.True(result.IsSuccess);

        for (var i = 0; i < 3; i++)
        {
            var start = points[i].Point;
            var end = points[(i + 1) % 3].Point;
            var chordMid = new Point3D((start.X + end.X) / 2, (start.Y + end.Y) / 2);
            var arcMid = ArcMidpoint(start, end, result.Result[i].Bulge);

            Assert.True(Sweep(result.Result[i].Bulge) < Math.PI);
            Assert.True(GeometryService.Get2DDistance(arcMid, new Point3D(0, 0))
                        > GeometryService.Get2DDistance(chordMid, new Point3D(0, 0)));
        }
    }

    [Fact]
    public void ToVertices_RadiusShorterThanHalfChord_ReturnsFail()
    {
        var area = new ProtectionArea(new List<ProtectionPoint>
        {
            new ProtectionPoint(new Point3D(0, 0), radius: 1),
            new ProtectionPoint(new Point3D(10, 0)),
            new ProtectionPoint(new Point3D(10, 10), isLastPoint: true),
        });

        var result = ProtectionOutlineService.ToVertices(area);

        Assert.False(result.IsSuccess);
        Assert.Contains("shorter than half its chord", result.Message);
    }

    [Fact]
    public void GetOutlines_SplitsAfterEachLastPoint()
    {
        var area = new ProtectionArea(new List<ProtectionPoint>
        {
            new(new Point3D(0, 0), 5, isLastPoint: true),
            new(new Point3D(10, 0)),
            new(new Point3D(20, 0), 3),
            new(new Point3D(20, 5), isLastPoint: true)
        });

        var outlines = ProtectionOutlineService.GetOutlines(area);

        Assert.Equal(2, outlines.Count);
        Assert.Single(outlines[0].Points);
        Assert.Equal(3, outlines[1].Points.Count);
    }

    [Fact]
    public void GetOutlines_SingleOutline_ReturnsItWhole()
    {
        var outlines = ProtectionOutlineService.GetOutlines(WireOutline(10, 10));

        var outline = Assert.Single(outlines);
        Assert.Equal(4, outline.Points.Count);
    }
}
