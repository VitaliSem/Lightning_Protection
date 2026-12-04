using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services.SN_4_04_03;

namespace LP.Core.Tests.Services.SN_4_04_03;

public class CombinedProtectionServiceTests
{
    private const LightningProtectionReliability Reliability = LightningProtectionReliability.P0_900;

    // h = 30 m, P = 0.900: Lmax = 5.75 * 30 = 172.5 m
    private static SingleRodLightningProtector Rod(double x, double y, double h = 30) => new(new Point3D(x, y, 0), h);

    [Fact]
    public void GetCombinedProtectionAreas_ThreeRodsWithinLmax_ReturnsEveryPair()
    {
        var rods = new[] { Rod(0, 0), Rod(50, 0), Rod(25, 40) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, Reliability, 5);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(new[] { (0, 1), (0, 2), (1, 2) }, result.Result.Pairs.Select(p => (p.Index1, p.Index2)));
        Assert.Empty(result.Result.SkippedPairs);
        Assert.Empty(result.Result.UnpairedIndices);
    }

    [Fact]
    public void GetCombinedProtectionAreas_FarRod_SkipsItsPairsAsBeyondLmaxAndLeavesItUnpaired()
    {
        var rods = new[] { Rod(0, 0), Rod(1000, 0), Rod(50, 0) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, Reliability, 5);

        Assert.True(result.IsSuccess, result.Message);
        var pair = Assert.Single(result.Result.Pairs);
        Assert.Equal((0, 2), (pair.Index1, pair.Index2));
        Assert.Equal(2, result.Result.SkippedPairs.Count);
        Assert.All(result.Result.SkippedPairs, s => Assert.True(s.IsBeyondLmax));
        Assert.All(result.Result.SkippedPairs, s => Assert.Contains("Lmax", s.Message));
        Assert.Equal(new[] { 1 }, result.Result.UnpairedIndices);
    }

    [Fact]
    public void GetCombinedProtectionAreas_HxAboveLowRod_SkipsItsPairsWithMessage()
    {
        var rods = new[] { Rod(0, 0), Rod(50, 0), Rod(25, 40, h: 10) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, Reliability, 15);

        Assert.True(result.IsSuccess, result.Message);
        var pair = Assert.Single(result.Result.Pairs);
        Assert.Equal((0, 1), (pair.Index1, pair.Index2));
        Assert.Equal(2, result.Result.SkippedPairs.Count);
        Assert.All(result.Result.SkippedPairs, s => Assert.False(s.IsBeyondLmax));
        Assert.All(result.Result.SkippedPairs, s => Assert.False(string.IsNullOrEmpty(s.Message)));
        Assert.Equal(new[] { 2 }, result.Result.UnpairedIndices);
    }

    [Fact]
    public void GetCombinedProtectionAreas_PairAreaEqualsDoubleRodArea()
    {
        var rods = new[] { Rod(0, 0), Rod(50, 0), Rod(25, 40) };
        var service = new LightningProtectionService();

        var result = service.GetCombinedProtectionAreas(rods, Reliability, 5);

        Assert.True(result.IsSuccess, result.Message);

        foreach (var pair in result.Result.Pairs)
        {
            var expected = service.GetDoubleRodProtectionArea(new DoubleRodLightningProtector(rods[pair.Index1], rods[pair.Index2]), Reliability, 5);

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
    public void GetCombinedProtectionAreas_FewerThanTwoRods_ReturnsFail()
    {
        Assert.False(CombinedProtectionService.GetCombinedProtectionAreas(new[] { Rod(0, 0) }, Reliability, 5).IsSuccess);
        Assert.False(CombinedProtectionService.GetCombinedProtectionAreas(Array.Empty<SingleRodLightningProtector>(), Reliability, 5).IsSuccess);
        Assert.False(CombinedProtectionService.GetCombinedProtectionAreas(null!, Reliability, 5).IsSuccess);
    }

    [Fact]
    public void GetCombinedProtectionAreas_NoPairWithinLmax_ReturnsFail()
    {
        var rods = new[] { Rod(0, 0), Rod(1000, 0), Rod(0, 1000) };

        var result = CombinedProtectionService.GetCombinedProtectionAreas(rods, Reliability, 5);

        Assert.False(result.IsSuccess);
        Assert.Contains("3 farther apart than Lmax", result.Message);
    }
}
