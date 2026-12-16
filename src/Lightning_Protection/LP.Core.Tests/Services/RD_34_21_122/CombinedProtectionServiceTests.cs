using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services.RD_34_21_122;

namespace LP.Core.Tests.Services.RD_34_21_122;

public class CombinedProtectionServiceTests
{
    // the control cases give values with 4 decimals
    private const double Tolerance = 1e-4;

    private static SingleRodLightningProtector Rod(double x, double y, double h) => new(new Point3D(x, y, 0), h);

    private static DoubleRodProtectionArea CalculatePair(SingleRodLightningProtector[] rods, int index1, int index2, ProtectionZoneType zone, double hx)
    {
        var result = DoubleRodProtectionService.Calculate(new DoubleRodLightningProtector(rods[index1], rods[index2]), zone, hx);

        Assert.True(result.IsSuccess, result.Message);

        return result.Result;
    }

    private static void AssertPair(DoubleRodProtectionArea pair, double l, double hc, double rc, double rcx)
    {
        Assert.True(pair.IsCombined);
        Assert.Equal(l, pair.L, Tolerance);
        Assert.Equal(hc, pair.Hc, Tolerance);
        Assert.Equal(rc, pair.Rc, Tolerance);
        Assert.Equal(rcx, pair.Rcx, Tolerance);
    }

    private static void AssertPairIndices(SingleRodLightningProtector[] rods, ProtectionZoneType zone, double hx, params (int, int)[] expected)
    {
        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, zone, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expected, result.Result.Pairs.Select(p => (p.Index1, p.Index2)));
    }

    private static void AssertInteriorProtected(SingleRodLightningProtector[] rods, ProtectionZoneType zone, double hx, bool expected)
    {
        var result = CombinedProtectionService.IsInteriorProtected(rods, zone, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expected, result.Result);
    }

    // -----------------------------------------------------------------------
    // Control cases (RD_34.21.122-87_calculation_test_cases.md, section 7)
    // -----------------------------------------------------------------------

    [Fact]
    public void MultipleRod_CR1_ThreeRodsZoneA_ProtectsTheInterior()
    {
        var rods = new[] { Rod(0, 0, 30), Rod(70, 0, 30), Rod(35, 60, 30) };

        AssertPairIndices(rods, ProtectionZoneType.A, 8, (0, 1), (1, 2), (2, 0));
        AssertPair(CalculatePair(rods, 0, 1, ProtectionZoneType.A, 8), 70.0, 18.34, 29.12, 16.4177);
        AssertPair(CalculatePair(rods, 1, 2, ProtectionZoneType.A, 8), 69.4622, 18.4363, 29.2319, 16.5474);
        AssertPair(CalculatePair(rods, 2, 0, ProtectionZoneType.A, 8), 69.4622, 18.4363, 29.2319, 16.5474);
        AssertInteriorProtected(rods, ProtectionZoneType.A, 8, true);
    }

    [Fact]
    public void MultipleRod_CR2_FourRodsZoneB_UsesNeighboursOnlyAndProtectsTheInterior()
    {
        var rods = new[] { Rod(0, 0, 35), Rod(80, 0, 35), Rod(80, 50, 35), Rod(0, 50, 35) };

        // no diagonal pairs (0, 2) or (1, 3)
        AssertPairIndices(rods, ProtectionZoneType.B, 10, (0, 1), (1, 2), (2, 3), (3, 0));
        AssertPair(CalculatePair(rods, 0, 1, ProtectionZoneType.B, 10), 80.0, 25.9, 52.5, 32.2297);
        AssertPair(CalculatePair(rods, 1, 2, ProtectionZoneType.B, 10), 50.0, 30.1, 52.5, 35.0581);
        AssertPair(CalculatePair(rods, 2, 3, ProtectionZoneType.B, 10), 80.0, 25.9, 52.5, 32.2297);
        AssertPair(CalculatePair(rods, 3, 0, ProtectionZoneType.B, 10), 50.0, 30.1, 52.5, 35.0581);
        AssertInteriorProtected(rods, ProtectionZoneType.B, 10, true);
    }

    [Fact]
    public void MultipleRod_CR3_HxAboveHcOfAPair_DoesNotProtectTheInterior()
    {
        var rods = new[] { Rod(0, 0, 30), Rod(100, 0, 31.0 - 1.0), Rod(100, 60, 30), Rod(0, 60, 30) };

        // a pair with rcx = 0 still gives an area: one outline per rod
        AssertPairIndices(rods, ProtectionZoneType.A, 14, (0, 1), (1, 2), (2, 3), (3, 0));
        var pair01 = CalculatePair(rods, 0, 1, ProtectionZoneType.A, 14);
        AssertPair(pair01, 100.0, 12.97, 22.88, 0);
        AssertPair(CalculatePair(rods, 1, 2, ProtectionZoneType.A, 14), 60.0, 20.13, 31.2, 9.5010);
        AssertPair(CalculatePair(rods, 2, 3, ProtectionZoneType.A, 14), 100.0, 12.97, 22.88, 0);
        AssertPair(CalculatePair(rods, 3, 0, ProtectionZoneType.A, 14), 60.0, 20.13, 31.2, 9.5010);
        Assert.Equal(45.8899, pair01.Lx1, Tolerance);
        Assert.Equal(45.8899, pair01.Lx2, Tolerance);
        AssertInteriorProtected(rods, ProtectionZoneType.A, 14, false);
    }

    [Fact]
    public void MultipleRod_CR4_FiveRodsOfTwoHeightsZoneB_ProtectsTheInterior()
    {
        var rods = new[] { Rod(45, 115, 45), Rod(-7.3, 77, 45), Rod(12.7, 15.5, 50), Rod(77.3, 15.5, 50), Rod(97.3, 77, 45) };

        AssertPairIndices(rods, ProtectionZoneType.B, 10, (0, 1), (1, 2), (2, 3), (3, 4), (4, 0));
        AssertPair(CalculatePair(rods, 0, 1, ProtectionZoneType.B, 10), 64.6474, 38.6494, 67.5, 50.0353);
        var pair12 = CalculatePair(rods, 1, 2, ProtectionZoneType.B, 10);
        AssertPair(pair12, 64.6703, 41.2962, 71.25, 53.9966);
        var pair23 = CalculatePair(rods, 2, 3, ProtectionZoneType.B, 10);
        AssertPair(pair23, 64.6, 43.956, 75.0, 57.9375);
        AssertPair(CalculatePair(rods, 3, 4, ProtectionZoneType.B, 10), 64.6703, 41.2962, 71.25, 53.9966);
        AssertPair(CalculatePair(rods, 4, 0, ProtectionZoneType.B, 10), 64.6474, 38.6494, 67.5, 50.0353);
        Assert.Equal(300, pair23.Lmax, Tolerance);
        Assert.Equal(270, pair12.Lmax, Tolerance);
        AssertInteriorProtected(rods, ProtectionZoneType.B, 10, true);
    }

    [Fact]
    public void MultipleRod_CR5_PairsBeyondLmax_SkipsThemAndDoesNotProtectTheInterior()
    {
        var rods = new[] { Rod(0, 0, 32), Rod(75, 0, 32), Rod(300, 40, 31.0 - 3.0), Rod(75, 75, 41.0 - 1.0), Rod(0, 75, 41.0 - 1.0) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, ProtectionZoneType.A, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(new[] { (0, 1), (3, 4), (4, 0) }, result.Result.Pairs.Select(p => (p.Index1, p.Index2)));
        Assert.Equal(new[] { (1, 2), (2, 3) }, result.Result.SkippedPairs.Select(p => (p.Index1, p.Index2)));
        Assert.All(result.Result.SkippedPairs, s => Assert.True(s.IsBeyondLmax));
        Assert.All(result.Result.SkippedPairs, s => Assert.Contains("Lmax", s.Message));
        Assert.Equal(new[] { 2 }, result.Result.UnpairedIndices);

        AssertPair(CalculatePair(rods, 0, 1, ProtectionZoneType.A, 10), 75.0, 19.4772, 30.8728, 15.0221);
        var pair12 = CalculatePair(rods, 1, 2, ProtectionZoneType.A, 10);
        Assert.False(pair12.IsCombined);
        Assert.Equal(228.5279, pair12.L, Tolerance);
        Assert.Equal(112, pair12.Lmax, Tolerance);
        var pair23 = CalculatePair(rods, 2, 3, ProtectionZoneType.A, 10);
        Assert.False(pair23.IsCombined);
        Assert.Equal(227.7060, pair23.L, Tolerance);
        AssertPair(CalculatePair(rods, 3, 4, ProtectionZoneType.A, 10), 75.0, 27.63, 40.8, 26.0334);
        AssertPair(CalculatePair(rods, 4, 0, ProtectionZoneType.A, 10), 75.0, 23.5536, 36.976, 21.2773);
        AssertInteriorProtected(rods, ProtectionZoneType.A, 10, false);
    }

    // -----------------------------------------------------------------------
    // Areas
    // -----------------------------------------------------------------------

    [Fact]
    public void GetCombinedProtectionAreas_PairAreaEqualsSnOutlineOfTheRdDoubleRod()
    {
        var rods = new[] { Rod(0, 0, 30), Rod(70, 0, 30), Rod(35, 60, 30) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, ProtectionZoneType.A, 8);

        Assert.True(result.IsSuccess, result.Message);

        foreach (var pair in result.Result.Pairs)
        {
            var expected = LP.Core.Services.SN_4_04_03.DoubleRodProtectionService.GetProtectionArea(
                CalculatePair(rods, pair.Index1, pair.Index2, ProtectionZoneType.A, 8));

            Assert.True(expected.IsSuccess, expected.Message);
            Assert.Equal(expected.Result.Points.Count, pair.Area.Points.Count);

            for (var i = 0; i < expected.Result.Points.Count; i++)
            {
                Assert.Equal(expected.Result.Points[i].Point.X, pair.Area.Points[i].Point.X, 9);
                Assert.Equal(expected.Result.Points[i].Point.Y, pair.Area.Points[i].Point.Y, 9);
                Assert.Equal(expected.Result.Points[i].Radius, pair.Area.Points[i].Radius);
                Assert.Equal(expected.Result.Points[i].IsLastPoint, pair.Area.Points[i].IsLastPoint);
            }
        }
    }

    [Fact]
    public void GetCombinedProtectionAreas_FailingPair_SkipsItWithMessage()
    {
        // rod 3 is above the 150 m limit of a double rod
        var rods = new[] { Rod(0, 0, 30), Rod(50, 0, 30), Rod(25, 40, 160) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, ProtectionZoneType.A, 5);

        Assert.True(result.IsSuccess, result.Message);
        var pair = Assert.Single(result.Result.Pairs);
        Assert.Equal((0, 1), (pair.Index1, pair.Index2));
        Assert.Equal(new[] { (1, 2), (2, 0) }, result.Result.SkippedPairs.Select(p => (p.Index1, p.Index2)));
        Assert.All(result.Result.SkippedPairs, s => Assert.False(s.IsBeyondLmax));
        Assert.All(result.Result.SkippedPairs, s => Assert.Contains("150", s.Message));
        Assert.Equal(new[] { 2 }, result.Result.UnpairedIndices);
    }

    [Fact]
    public void GetCombinedProtectionAreas_NoPairWithinLmax_ReturnsFail()
    {
        var rods = new[] { Rod(0, 0, 30), Rod(1000, 0, 30), Rod(0, 1000, 30) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, ProtectionZoneType.A, 5);

        Assert.False(result.IsSuccess);
        Assert.Contains("3 farther apart than Lmax", result.Message);
    }

    // -----------------------------------------------------------------------
    // Input validation
    // -----------------------------------------------------------------------

    [Fact]
    public void GetCombinedProtectionAreas_FewerThanThreeRods_ReturnsFail()
    {
        Assert.False(CombinedProtectionService.GetCombinedProtectionAreas(null!, ProtectionZoneType.A, 5).IsSuccess);
        Assert.False(CombinedProtectionService.GetCombinedProtectionAreas(new[] { Rod(0, 0, 30), Rod(50, 0, 30) }, ProtectionZoneType.A, 5).IsSuccess);
    }

    [Fact]
    public void IsInteriorProtected_FewerThanThreeRods_ReturnsFail()
    {
        Assert.False(CombinedProtectionService.IsInteriorProtected(null!, ProtectionZoneType.A, 5).IsSuccess);
        Assert.False(CombinedProtectionService.IsInteriorProtected(new[] { Rod(0, 0, 30), Rod(50, 0, 30) }, ProtectionZoneType.A, 5).IsSuccess);
    }

    [Fact]
    public void IsInteriorProtected_FailingPair_FailsAndNamesThePair()
    {
        // rod 3 is above the 150 m limit of a double rod
        var rods = new[] { Rod(0, 0, 30), Rod(50, 0, 30), Rod(25, 40, 160) };

        var result = CombinedProtectionService.IsInteriorProtected(rods, ProtectionZoneType.A, 5);

        Assert.False(result.IsSuccess);
        Assert.Contains("Pair 2-3", result.Message);
    }
}
