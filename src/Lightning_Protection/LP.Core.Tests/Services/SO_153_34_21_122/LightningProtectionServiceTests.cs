using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Services;
using LP.Core.Services.SN_4_04_03;

namespace LP.Core.Tests.Services.SO_153_34_21_122;

// Control cases of docs/methodologies/SO_153-34.21.122-2003/SO_153-34.21.122-2003_calculation_test_cases.md,
// calculated by the service the factory gives for SO 153-34.21.122-2003 (the SN 4.04.03 one)
public class LightningProtectionServiceTests
{
    private const double Tolerance = 0.005;

    private static ILightningProtectionService CreateService() =>
        LightningProtectionServiceFactory.Create(CalculationMethod.SO_153_34_21_122).Result;

    [Theory]
    [InlineData(25.0, LightningProtectionReliability.P0_900, 0.0, 30.00)]     // SR-1
    [InlineData(140.0, LightningProtectionReliability.P0_900, 40.0, 107.81)]  // SR-2
    [InlineData(50.0, LightningProtectionReliability.P0_990, 12.0, 27.00)]    // SR-3
    [InlineData(20.0, LightningProtectionReliability.P0_999, 5.0, 7.71)]      // SR-4
    [InlineData(120.0, LightningProtectionReliability.P0_999, 30.0, 33.30)]   // SR-5
    public void SingleRod_ControlCases_GiveTheDocumentedRadius(
        double h, LightningProtectionReliability reliability, double hx, double expectedRx)
    {
        var protector = new SingleRodLightningProtector(new Point3D(100, 200, 0), h);

        var result = CreateService().GetSingleRodProtectionArea(protector, reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expectedRx, Assert.Single(result.Result.Points).Radius!.Value, Tolerance);
    }

    [Theory]
    [InlineData(25.0, 25.0, LightningProtectionReliability.P0_900, 8.0, 23.71, 23.71)]     // SW-1
    [InlineData(30.0, 24.0, LightningProtectionReliability.P0_990, 10.0, 16.62, 10.93)]    // SW-2
    [InlineData(50.0, 50.0, LightningProtectionReliability.P0_990, 15.0, 29.24, 29.24)]    // SW-3
    [InlineData(20.0, 20.0, LightningProtectionReliability.P0_999, 6.0, 8.40, 8.40)]       // SW-4
    [InlineData(110.0, 105.0, LightningProtectionReliability.P0_999, 30.0, 39.97, 37.51)]  // SW-5
    public void SingleWire_ControlCases_GiveTheDocumentedRadii(
        double hA, double hB, LightningProtectionReliability reliability, double hx, double expectedRx1, double expectedRx2)
    {
        var protector = new SingleWireLightningProtector(new Point3D(0, 0, 0), hA, new Point3D(60, 0, 0), hB);

        var result = SingleWireProtectionService.Calculate(protector, reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expectedRx1, result.Result.Radius1, Tolerance);
        Assert.Equal(expectedRx2, result.Result.Radius2, Tolerance);
    }

    [Theory]
    [InlineData(30.0, 30.0, 60.0, LightningProtectionReliability.P0_990, 10.0, 14.00, 14.00, 14.00)]    // DR-1
    [InlineData(30.0, 30.0, 90.0, LightningProtectionReliability.P0_990, 10.0, 14.00, 14.00, 9.71)]     // DR-2
    [InlineData(60.0, 60.0, 150.0, LightningProtectionReliability.P0_999, 15.0, 21.11, 21.11, 16.83)]   // DR-4
    [InlineData(100.0, 120.0, 200.0, LightningProtectionReliability.P0_990, 25.0, 48.12, 61.56, 50.39)] // DR-5
    public void DoubleRod_ControlCasesWithOneSection_GiveTheDocumentedRadii(double h1, double h2, double distance,
        LightningProtectionReliability reliability, double hx, double expectedRx1, double expectedRx2, double expectedRcx)
    {
        var result = DoubleRodProtectionService.Calculate(MakeDoubleRod(h1, h2, distance), reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.True(result.Result.IsCombined);
        Assert.Equal(expectedRx1, result.Result.Rod1Area.Radius, Tolerance);
        Assert.Equal(expectedRx2, result.Result.Rod2Area.Radius, Tolerance);
        Assert.Equal(expectedRcx, result.Result.Rcx, Tolerance);
    }

    [Fact]
    public void DoubleRod_ControlCaseDR3WithDifferentHeights_GivesTwoSections()
    {
        var result = DoubleRodProtectionService.Calculate(MakeDoubleRod(40, 32, 150), LightningProtectionReliability.P0_900, 12);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(31.06, result.Result.Rod1Area.Radius, Tolerance);
        Assert.Equal(21.46, result.Result.Rod2Area.Radius, Tolerance);
        Assert.Equal(68.63, result.Result.Lx1, Tolerance);
        Assert.Equal(66.12, result.Result.Lx2, Tolerance);
    }

    [Fact]
    public void Combined_ControlCaseCR1_UsesEveryPair()
    {
        var rods = new[]
        {
            new SingleRodLightningProtector(new Point3D(0, 0, 0), 30),
            new SingleRodLightningProtector(new Point3D(70, 0, 0), 30),
            new SingleRodLightningProtector(new Point3D(35, 60, 0), 30)
        };

        var result = CreateService().GetCombinedProtectionAreas(rods, LightningProtectionReliability.P0_990, 8);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(new[] { (0, 1), (0, 2), (1, 2) }, result.Result.Pairs.Select(p => (p.Index1, p.Index2)));
        Assert.Empty(result.Result.SkippedPairs);
        Assert.Empty(result.Result.UnpairedIndices);
    }

    private static DoubleRodLightningProtector MakeDoubleRod(double h1, double h2, double distance) =>
        new DoubleRodLightningProtector(
            new SingleRodLightningProtector(new Point3D(0, 0, 0), h1),
            new SingleRodLightningProtector(new Point3D(distance, 0, 0), h2));
}
