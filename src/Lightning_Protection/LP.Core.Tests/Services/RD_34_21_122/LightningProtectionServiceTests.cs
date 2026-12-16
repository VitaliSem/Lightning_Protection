using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.DoubleWire;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Services;
using LP.Core.Services.RD_34_21_122;

namespace LP.Core.Tests.Services.RD_34_21_122;

// The RD service of the factory: RD calculations drawn by the shared SN outline builders.
public class LightningProtectionServiceTests
{
    private const double Tolerance = 1e-4;

    private static ILightningProtectionService CreateService()
    {
        var result = LightningProtectionServiceFactory.Create(CalculationMethod.RD_34_21_122);

        Assert.True(result.IsSuccess, result.Message);

        return result.Result;
    }

    private static LightningProtectionReliability Zone(ProtectionZoneType zone) => ProtectionZoneHelper.ToReliability(zone);

    private static SingleRodLightningProtector Rod(double x, double y, double h) => new(new Point3D(x, y, 0), h);

    private static void AssertSameArea(ProtectionArea expected, ProtectionArea actual)
    {
        Assert.Equal(expected.Points.Count, actual.Points.Count);

        for (var i = 0; i < expected.Points.Count; i++)
        {
            Assert.Equal(expected.Points[i].Point.X, actual.Points[i].Point.X, Tolerance);
            Assert.Equal(expected.Points[i].Point.Y, actual.Points[i].Point.Y, Tolerance);
            Assert.Equal(expected.Points[i].Radius, actual.Points[i].Radius);
            Assert.Equal(expected.Points[i].IsLastPoint, actual.Points[i].IsLastPoint);
        }
    }

    [Fact]
    public void GetSingleRodProtectionArea_SR1_ReturnsCircleOfTheRdRadius()
    {
        var result = CreateService().GetSingleRodProtectionArea(Rod(10, 20, 25), Zone(ProtectionZoneType.A), 0);

        Assert.True(result.IsSuccess, result.Message);
        var circle = Assert.Single(result.Result.Points);
        Assert.Equal(10, circle.Point.X, Tolerance);
        Assert.Equal(20, circle.Point.Y, Tolerance);
        Assert.Equal(26.25, circle.Radius!.Value, Tolerance);
        Assert.True(circle.IsLastPoint);
    }

    [Fact]
    public void GetSingleRodProtectionArea_HxAtConeHeight_FailsWithNoArea()
    {
        // zone A, h = 25: h0 = 21.25
        var result = CreateService().GetSingleRodProtectionArea(Rod(0, 0, 25), Zone(ProtectionZoneType.A), 21.25);

        Assert.False(result.IsSuccess);
        Assert.Contains("no protection area", result.Message);
    }

    [Fact]
    public void GetSingleRodProtectionArea_ReliabilityWithoutZone_FailsNamingTheZones()
    {
        var result = CreateService().GetSingleRodProtectionArea(Rod(0, 0, 25),
            LightningProtectionReliability.P0_990, 0);

        Assert.False(result.IsSuccess);
        Assert.Contains("0.995", result.Message);
    }

    [Fact]
    public void GetSingleWireProtectionArea_SW1_IsTheSnOutlineOfTheRdWire()
    {
        var wire = new SingleWireLightningProtector(new Point3D(0, 0, 0), 27, new Point3D(60, 0, 0), 27);
        var calculation = SingleWireProtectionService.Calculate(wire, LightningProtectionReliability.P0_995, 8);
        Assert.True(calculation.IsSuccess, calculation.Message);

        var result = CreateService().GetSingleWireProtectionArea(wire, Zone(ProtectionZoneType.A), 8);

        Assert.True(result.IsSuccess, result.Message);
        AssertSameArea(ProtectionAreaService.GetSingleWireProtectionArea(calculation.Result).Result,
            result.Result);
        Assert.Equal(20.0699, result.Result.Points[1].Radius!.Value, Tolerance);
    }

    [Fact]
    public void GetDoubleRodProtectionArea_DR2_IsTheSnOutlineOfTheRdDoubleRod()
    {
        var pair = new DoubleRodLightningProtector(Rod(0, 0, 30), Rod(50, 0, 30));
        var calculation = DoubleRodProtectionService.Calculate(pair, LightningProtectionReliability.P0_995, 10);
        Assert.True(calculation.IsSuccess, calculation.Message);

        var result = CreateService().GetDoubleRodProtectionArea(pair, Zone(ProtectionZoneType.A), 10);

        Assert.True(result.IsSuccess, result.Message);
        AssertSameArea(ProtectionAreaService.GetDoubleRodProtectionArea(calculation.Result).Result,
            result.Result);
    }

    [Fact]
    public void GetDoubleRodProtectionArea_N4_BeyondLmax_Fails()
    {
        // zone A: Lmax = 4 * 30 = 120 m
        var pair = new DoubleRodLightningProtector(Rod(0, 0, 30), Rod(130, 0, 30));

        var result = CreateService().GetDoubleRodProtectionArea(pair, Zone(ProtectionZoneType.A), 10);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void GetDoubleWireProtectionArea_IsNotImplemented()
    {
        var wire = new SingleWireLightningProtector(new Point3D(0, 0, 0), 27, new Point3D(60, 0, 0), 27);

        Assert.Throws<NotImplementedException>(() => CreateService().GetDoubleWireProtectionArea(
            new DoubleWireLightningProtector(wire, wire), Zone(ProtectionZoneType.A), 0));
    }

    [Fact]
    public void GetCombinedProtectionAreas_CR2_IsTheRdCalculationOfEveryPairWithinLmax()
    {
        var rods = new[] { Rod(0, 0, 35), Rod(80, 0, 35), Rod(80, 50, 35), Rod(0, 50, 35) };
        var expected = CombinedProtectionService.GetCombinedProtectionAreas(rods, LightningProtectionReliability.P0_950, 10);
        Assert.True(expected.IsSuccess, expected.Message);

        var result = CreateService().GetCombinedProtectionAreas(rods, Zone(ProtectionZoneType.B), 10);

        Assert.True(result.IsSuccess, result.Message);
        // zone B: Lmax = 6 * 35 = 210 m, so the diagonals pair too
        Assert.Equal([(0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3)], result.Result.Pairs.Select(p => (p.Index1, p.Index2)));

        for (var i = 0; i < expected.Result.Pairs.Count; i++)
            AssertSameArea(expected.Result.Pairs[i].Area, result.Result.Pairs[i].Area);
    }

    [Fact]
    public void GetCombinedProtectionAreas_TwoRods_GivesTheirPair()
    {
        var result = CreateService().GetCombinedProtectionAreas(new[] { Rod(0, 0, 30), Rod(50, 0, 30) },
            Zone(ProtectionZoneType.A), 5);

        Assert.True(result.IsSuccess, result.Message);
        var pair = Assert.Single(result.Result.Pairs);
        Assert.Equal((0, 1), (pair.Index1, pair.Index2));
    }

    [Fact]
    public void GetCombinedProtectionAreas_ReliabilityWithoutZone_Fails()
    {
        var result = CreateService().GetCombinedProtectionAreas(new[] { Rod(0, 0, 30), Rod(50, 0, 30) },
            LightningProtectionReliability.P0_990, 5);

        Assert.False(result.IsSuccess);
        Assert.Contains("0.995", result.Message);
    }
}