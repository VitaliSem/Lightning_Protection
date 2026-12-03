using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services;
using LP.Core.Services.SN_4_04_03;

namespace LP.Core.Tests.Services.SN_4_04_03;

public class DoubleRodProtectionServiceGetProtectionAreaTests
{
    private const double Precision = 1e-6;

    private static DoubleRodLightningProtector MakeProtector(Point3D p1, double h1, Point3D p2, double h2) =>
        new(new SingleRodLightningProtector(p1, h1), new SingleRodLightningProtector(p2, h2));

    // the area split into its closed outlines
    private static List<ProtectionArea> Build(DoubleRodLightningProtector protector, LightningProtectionReliability reliability, double hx)
    {
        var calculation = DoubleRodProtectionService.Calculate(protector, reliability, hx);
        Assert.True(calculation.IsSuccess, calculation.Message);

        var area = DoubleRodProtectionService.GetProtectionArea(calculation.Result);
        Assert.True(area.IsSuccess, area.Message);

        return ProtectionOutlineService.GetOutlines(area.Result);
    }

    private static double Distance(Point3D a, Point3D b) => GeometryService.Get2DDistance(a, b);

    // the outline turns into polyline vertices, and every arc keeps its radius about one of the rods
    private static void AssertDrawable(ProtectionArea outline, params Point3D[] centers)
    {
        var vertices = ProtectionOutlineService.ToVertices(outline);
        Assert.True(vertices.IsSuccess, vertices.Message);

        if (outline.Points.Count == 1)
            return;

        for (var i = 0; i < outline.Points.Count; i++)
        {
            if (!outline.Points[i].Radius.HasValue)
                continue;

            var start = vertices.Result[i].Point;
            var end = vertices.Result[(i + 1) % vertices.Result.Count].Point;
            var bulge = vertices.Result[i].Bulge;
            var chordX = end.X - start.X;
            var chordY = end.Y - start.Y;

            // arc midpoint: bulge * chord / 2 to the right of the chord midpoint
            var mid = new Point3D(start.X + chordX / 2 + chordY * bulge / 2, start.Y + chordY / 2 - chordX * bulge / 2, 0);

            Assert.Contains(centers, c => Math.Abs(Distance(c, mid) - outline.Points[i].Radius!.Value) < 1e-6);
        }
    }

    [Fact]
    public void GetProtectionArea_NullArea_ReturnsFail()
    {
        var result = DoubleRodProtectionService.GetProtectionArea(null!);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Message);
    }

    // -------------------------------------------------------------------------
    // L > Lmax: the rods do not work together
    // -------------------------------------------------------------------------

    [Fact]
    public void GetProtectionArea_NotCombined_ReturnsFail()
    {
        // h=30, P0_990: Lmax=142.5 < L=200
        var calculation = DoubleRodProtectionService.Calculate(
            MakeProtector(new Point3D(0, 0, 0), 30, new Point3D(200, 0, 0), 30), LightningProtectionReliability.P0_990, 10);
        Assert.True(calculation.IsSuccess);

        var result = DoubleRodProtectionService.GetProtectionArea(calculation.Result);

        Assert.False(result.IsSuccess);
        Assert.Contains("do not work together", result.Message);
        Assert.Contains("142.5", result.Message);
    }

    // -------------------------------------------------------------------------
    // hx < hc: one outline through the points at rcx from the middle
    // -------------------------------------------------------------------------

    [Fact]
    public void GetProtectionArea_DocExample_MiddlePointsAtRcx()
    {
        // doc example: h=30, L=90, P0_990, hx=10 => rx=14, hc=16.8, rcx=24*(16.8-10)/16.8
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(90, 0, 0);
        var rcx = 24.0 * (16.8 - 10) / 16.8;

        var outlines = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 10);

        var outline = Assert.Single(outlines);
        Assert.Equal(6, outline.Points.Count);
        Assert.True(outline.Points[5].IsLastPoint);
        Assert.Equal(45, outline.Points[1].Point.X, Precision);
        Assert.Equal(rcx, outline.Points[1].Point.Y, Precision);
        Assert.Equal(45, outline.Points[4].Point.X, Precision);
        Assert.Equal(-rcx, outline.Points[4].Point.Y, Precision);
        Assert.Equal(14.0, outline.Points[2].Radius!.Value, Precision);
        Assert.Equal(14.0, outline.Points[5].Radius!.Value, Precision);
        AssertDrawable(outline, c1, c2);
    }

    [Fact]
    public void GetProtectionArea_HxBelowHc_TangentPointsOnCircles()
    {
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(90, 0, 0);

        var outline = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 10).Single();

        Assert.Equal(14.0, Distance(c1, outline.Points[0].Point), Precision);
        Assert.Equal(14.0, Distance(c2, outline.Points[2].Point), Precision);
        Assert.Equal(14.0, Distance(c2, outline.Points[3].Point), Precision);
        Assert.Equal(14.0, Distance(c1, outline.Points[5].Point), Precision);

        // the line from the middle point touches circle 2: radius at the tangent point is perpendicular to it
        var m = outline.Points[1].Point;
        var t = outline.Points[2].Point;
        var dot = (t.X - c2.X) * (t.X - m.X) + (t.Y - c2.Y) * (t.Y - m.Y);
        Assert.Equal(0, dot, 1e-6);
    }

    [Fact]
    public void GetProtectionArea_NoSag_GivesStadium()
    {
        // h=30, L=40 <= Lc=67.5, P0_990: hc=h0 => rcx=rx, the middle point lies on the common tangent
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(40, 0, 0);

        var outline = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 10).Single();

        Assert.Equal(0, outline.Points[0].Point.X, Precision);
        Assert.Equal(14.0, outline.Points[0].Point.Y, Precision);
        Assert.Equal(14.0, outline.Points[1].Point.Y, Precision);
        Assert.Equal(40, outline.Points[2].Point.X, Precision);
        Assert.Equal(14.0, outline.Points[2].Point.Y, Precision);
        AssertDrawable(outline, c1, c2);
    }

    [Fact]
    public void GetProtectionArea_UnequalHeights_ArcsKeepOwnRadii()
    {
        // h1=30, h2=40, L=60, P0_990, hx=5
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(60, 0, 0);
        var rx1 = 24.0 * (24 - 5) / 24;
        var h02 = 0.8 * 40;
        var rx2 = (0.8 - 1.43e-3 * 10) * 40 * (h02 - 5) / h02;

        var outline = Build(MakeProtector(c1, 30, c2, 40), LightningProtectionReliability.P0_990, 5).Single();

        var radii = outline.Points.Where(p => p.Radius.HasValue).Select(p => p.Radius!.Value).OrderBy(r => r).ToList();
        Assert.Equal(new[] { rx1, rx2 }.OrderBy(r => r), radii, new ToleranceComparer());
        AssertDrawable(outline, c1, c2);
    }

    [Fact]
    public void GetProtectionArea_DiagonalRods_RotatesWithAxis()
    {
        // the doc example turned by 90 degrees: rods on the Y axis
        var c1 = new Point3D(10, 20, 0);
        var c2 = new Point3D(10, 110, 0);
        var rcx = 24.0 * (16.8 - 10) / 16.8;

        var outline = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 10).Single();

        // the upper side of the axis lies to the left of the direction from rod 1 to rod 2
        Assert.Equal(10 - rcx, outline.Points[1].Point.X, Precision);
        Assert.Equal(65, outline.Points[1].Point.Y, Precision);
        AssertDrawable(outline, c1, c2);
    }

    // -------------------------------------------------------------------------
    // hx >= hc: a separate outline per rod
    // -------------------------------------------------------------------------

    [Fact]
    public void GetProtectionArea_HxAboveHc_TwoOutlinesWithApexOnAxis()
    {
        // h=30, L=90, P0_990, hx=20 > hc=16.8: lx=90*(24-20)/(2*(24-16.8)), rx=24*(24-20)/24=4
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(90, 0, 0);
        var lx = 90.0 * 4 / (2 * 7.2);

        var outlines = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 20);

        Assert.Equal(2, outlines.Count);
        Assert.Equal(3, outlines[0].Points.Count);
        Assert.Equal(lx, outlines[0].Points[0].Point.X, Precision);
        Assert.Equal(0, outlines[0].Points[0].Point.Y, Precision);
        Assert.Equal(90 - lx, outlines[1].Points[0].Point.X, Precision);
        Assert.Equal(4.0, outlines[0].Points[1].Radius!.Value, Precision);
        Assert.True(outlines[0].Points[2].IsLastPoint);
        AssertDrawable(outlines[0], c1);
        AssertDrawable(outlines[1], c2);
    }

    [Fact]
    public void GetProtectionArea_HxAboveHc_BothOutlinesInOneArea()
    {
        // same case: one area of 6 points, each part closed by its own last point
        var calculation = DoubleRodProtectionService.Calculate(
            MakeProtector(new Point3D(0, 0, 0), 30, new Point3D(90, 0, 0), 30), LightningProtectionReliability.P0_990, 20);

        var area = DoubleRodProtectionService.GetProtectionArea(calculation.Result);

        Assert.True(area.IsSuccess);
        Assert.Equal(6, area.Result.Points.Count);
        Assert.Equal(new[] { 2, 5 }, area.Result.Points.Select((p, i) => (p, i)).Where(x => x.p.IsLastPoint).Select(x => x.i));
    }

    [Fact]
    public void GetProtectionArea_HxJustAboveHc_TwoDrawableOutlines()
    {
        // h=30, L=140, P0_990: hc=(142.5-140)/(142.5-67.5)*24=0.8 < hx=2
        var c1 = new Point3D(0, 0, 0);
        var c2 = new Point3D(140, 0, 0);

        var outlines = Build(MakeProtector(c1, 30, c2, 30), LightningProtectionReliability.P0_990, 2);

        Assert.Equal(2, outlines.Count);
        AssertDrawable(outlines[0], c1);
        AssertDrawable(outlines[1], c2);
    }

    [Fact]
    public void GetProtectionArea_ApexInsideCircle_GivesCircle()
    {
        var area = new DoubleRodProtectionArea(
            new SingleRodProtectionArea(new Point3D(0, 0, 0), 10),
            new SingleRodProtectionArea(new Point3D(50, 0, 0), 10),
            h0: 24, r0: 24, l: 50, lmax: 100, lc: 60, hc: 5, isCombined: true, rc: 24, rcx: 0, lx1: 8, lx2: 8);

        var outlines = ProtectionOutlineService.GetOutlines(DoubleRodProtectionService.GetProtectionArea(area).Result);

        Assert.Equal(2, outlines.Count);
        Assert.All(outlines, o => Assert.Single(o.Points));
    }

    [Fact]
    public void GetProtectionArea_OneRodBelowHx_OnlyOtherRodOutline()
    {
        // h1=20 (h0=16), h2=40 (h0=32), L=80, P0_990: Lmax=95, Lc=45, hc=(95-80)/(95-45)*24=7.2;
        // hx=18 leaves rod 1 without area, rod 2 reaches lx2=80*(32-18)/(2*(32-7.2)) towards rod 1
        var c2 = new Point3D(80, 0, 0);
        var lx2 = 80.0 * 14 / (2 * 24.8);

        var outlines = Build(MakeProtector(new Point3D(0, 0, 0), 20, c2, 40), LightningProtectionReliability.P0_990, 18);

        var outline = Assert.Single(outlines);
        Assert.Equal(80 - lx2, outline.Points[0].Point.X, Precision);
        AssertDrawable(outline, c2);
    }

    private sealed class ToleranceComparer : IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Abs(x - y) < 1e-6;

        public int GetHashCode(double obj) => 0;
    }
}
