using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services.RD_34_21_122;

namespace LP.Core.Tests.Services.RD_34_21_122;

public class DoubleRodProtectionServiceTests
{
    // the control cases give values with 4 decimals
    private const double Tolerance = 1e-4;

    private static SingleRodLightningProtector Rod(double x, double y, double h) => new(new Point3D(x, y, 0), h);

    private static DoubleRodLightningProtector Pair(double h1, double h2, double distance) =>
        new(Rod(0, 0, h1), Rod(distance, 0, h2));

    // -----------------------------------------------------------------------
    // Control cases (RD_34.21.122-87_calculation_test_cases.md, section 6)
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(0.0, 0.0, 30.0, 25.0, 0.0, 30.0, LightningProtectionReliability.P0_950, 10.0,
        28.6957, 28.6957, 25.0, 180.0, 27.6, 45.0, 28.6957, 12.5, 12.5)]                // DR-1
    [InlineData(0.0, 0.0, 30.0, 50.0, 0.0, 30.0, LightningProtectionReliability.P0_995, 10.0,
        18.9647, 18.9647, 50.0, 120.0, 21.92, 31.2, 16.9664, 25.0, 25.0)]               // DR-2
    [InlineData(0.0, 0.0, 40.0, 120.0, 90.0, 33.5 - 1.5, LightningProtectionReliability.P0_950, 12.0,
        40.4348, 28.4348, 150.0, 192.0, 17.16, 54.0, 16.2378, 75.0, 75.0)]              // DR-3
    [InlineData(200.0, 300.0, 60.0, 200.0, 450.0, 60.0, LightningProtectionReliability.P0_995, 36.0,
        17.2941, 17.2941, 150.0, 240.0, 34.08, 52.92, 0.0, 66.4894, 66.4894)]           // DR-4
    [InlineData(0.0, 0.0, 101.5 - 1.5, 200.0, 0.0, 120.0, LightningProtectionReliability.P0_950, 25.0,
        109.2391, 139.2391, 200.0, 600.0, 88.6, 165.0, 118.4424, 100.0, 100.0)]         // DR-5
    public void Calculate_ControlCase_ReturnsDocumentedValues(
        double x1, double y1, double h1, double x2, double y2, double h2, LightningProtectionReliability reliability, double hx,
        double expectedRx1, double expectedRx2, double expectedL, double expectedLmax, double expectedHc,
        double expectedRc, double expectedRcx, double expectedLx1, double expectedLx2)
    {
        var result = DoubleRodProtectionService.Calculate(new DoubleRodLightningProtector(Rod(x1, y1, h1), Rod(x2, y2, h2)), reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        var area = result.Result;
        Assert.True(area.IsCombined);
        Assert.Equal(expectedRx1, area.Rod1Area.Radius, Tolerance);
        Assert.Equal(expectedRx2, area.Rod2Area.Radius, Tolerance);
        Assert.Equal(expectedL, area.L, Tolerance);
        Assert.Equal(expectedLmax, area.Lmax, Tolerance);
        Assert.Equal(expectedHc, area.Hc, Tolerance);
        Assert.Equal(expectedRc, area.Rc, Tolerance);
        Assert.Equal(expectedRcx, area.Rcx, Tolerance);
        Assert.Equal(expectedLx1, area.Lx1, Tolerance);
        Assert.Equal(expectedLx2, area.Lx2, Tolerance);
    }

    [Theory]
    [InlineData(40.0, 150.0, LightningProtectionReliability.P0_950, 21.4)]  // DR-3, hc1
    [InlineData(32.0, 150.0, LightningProtectionReliability.P0_950, 12.92)] // DR-3, hc2
    [InlineData(100.0, 200.0, LightningProtectionReliability.P0_950, 78.0)] // DR-5, hc1
    [InlineData(120.0, 200.0, LightningProtectionReliability.P0_950, 99.2)] // DR-5, hc2
    [InlineData(30.0, 50.0, LightningProtectionReliability.P0_995, 21.92)]  // DR-2
    [InlineData(30.0, 25.0, LightningProtectionReliability.P0_950, 27.6)]   // DR-1, L <= h: hc = h0
    public void CalculateIntermediateHeight_ControlCase_ReturnsDocumentedValue(
        double h, double l, LightningProtectionReliability reliability, double expected)
    {
        Assert.Equal(expected, DoubleRodProtectionService.CalculateIntermediateHeight(h, l, reliability), Tolerance);
    }

    [Fact]
    public void Calculate_UnequalHeights_AveragesConeParameters()
    {
        // DR-3: h0 = (36.8 + 29.44) / 2, r0 = (60 + 48) / 2
        var result = DoubleRodProtectionService.Calculate(
            new DoubleRodLightningProtector(Rod(0, 0, 40), Rod(120, 90, 32)), LightningProtectionReliability.P0_950, 12);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(33.12, result.Result.H0, Tolerance);
        Assert.Equal(54, result.Result.R0, Tolerance);
        Assert.Equal(32, result.Result.Lc, Tolerance);
    }

    // -----------------------------------------------------------------------
    // Distance branches of item 2.1
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_DistanceEqualToHeight_KeepsTheConeOfASingleRod()
    {
        // h = 30, zone A: hc = h0 = 25.5, rc = r0 = 31.2, rcx = rx
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 30), LightningProtectionReliability.P0_995, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(25.5, result.Result.Hc, Tolerance);
        Assert.Equal(31.2, result.Result.Rc, Tolerance);
        Assert.Equal(result.Result.Rod1Area.Radius, result.Result.Rcx, Tolerance);
    }

    [Fact]
    public void Calculate_ZoneADistanceEqualToTwiceHeight_DoesNotReduceRc()
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 60), LightningProtectionReliability.P0_995, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(31.2, result.Result.Rc, Tolerance);
    }

    [Fact]
    public void Calculate_ZoneADistanceAboveTwiceHeight_ReducesRc()
    {
        // rc = 31.2 * (1 - 0.2 * (61 - 60) / 30)
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 61), LightningProtectionReliability.P0_995, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(31.2 * (1 - 0.2 / 30), result.Result.Rc, Tolerance);
    }

    [Fact]
    public void Calculate_ZoneBDistanceAboveTwiceHeight_KeepsRc()
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 100), LightningProtectionReliability.P0_950, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(45, result.Result.Rc, Tolerance);
    }

    // -----------------------------------------------------------------------
    // Lmax: 4h for zone A, 6h for zone B, by the lower rod for different heights
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(LightningProtectionReliability.P0_995, 120.0, true)]
    [InlineData(LightningProtectionReliability.P0_995, 120.01, false)]
    [InlineData(LightningProtectionReliability.P0_950, 180.0, true)]
    [InlineData(LightningProtectionReliability.P0_950, 180.01, false)]
    public void Calculate_DistanceAroundLmax_CombinesOnlyUpToLmax(LightningProtectionReliability reliability, double distance, bool expected)
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, distance), reliability, 5);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expected, result.Result.IsCombined);
    }

    [Fact]
    public void Calculate_N4_BeyondLmax_ReturnsSingleRods()
    {
        // h = 30, zone A: Lmax = 120 < L = 130
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 130), LightningProtectionReliability.P0_995, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.False(result.Result.IsCombined);
        Assert.Equal(120, result.Result.Lmax, Tolerance);
        Assert.Equal(0, result.Result.Hc);
        Assert.Equal(0, result.Result.Rcx);
        Assert.True(result.Result.Rod1Area.Radius > 0);
    }

    [Theory]
    [InlineData(120.0, true)]
    [InlineData(121.0, false)]
    public void Calculate_UnequalHeights_LmaxFollowsTheLowerRod(double distance, bool expected)
    {
        // h = 30 and 40, zone A: Lmax = 4 * 30
        var result = DoubleRodProtectionService.Calculate(Pair(30, 40, distance), LightningProtectionReliability.P0_995, 5);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expected, result.Result.IsCombined);
        Assert.Equal(120, result.Result.Lmax, Tolerance);
    }

    // -----------------------------------------------------------------------
    // Section at hx: one common section below hc, one per rod at or above hc
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_HxJustBelowHc_GivesOneCommonSection()
    {
        var hc = DoubleRodProtectionService.CalculateIntermediateHeight(30, 50, LightningProtectionReliability.P0_995);

        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 50), LightningProtectionReliability.P0_995, hc - 0.01);

        Assert.True(result.IsSuccess, result.Message);
        Assert.True(result.Result.Rcx > 0);
        Assert.Equal(25, result.Result.Lx1, Tolerance);
    }

    [Fact]
    public void Calculate_HxEqualToHc_GivesSeparateSections()
    {
        var hc = DoubleRodProtectionService.CalculateIntermediateHeight(30, 50, LightningProtectionReliability.P0_995);

        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 50), LightningProtectionReliability.P0_995, hc);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0, result.Result.Rcx);
        // at hx = hc the section length reaches the middle of the pair
        Assert.Equal(25, result.Result.Lx1, Tolerance);
        Assert.Equal(25, result.Result.Lx2, Tolerance);
    }

    // -----------------------------------------------------------------------
    // Negative checks and input validation
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_N3_RodAbove150m_ReturnsFail()
    {
        var result = DoubleRodProtectionService.Calculate(Pair(160, 140, 100), LightningProtectionReliability.P0_995, 10);

        Assert.False(result.IsSuccess);
        Assert.Contains("150", result.Message);
    }

    [Fact]
    public void Calculate_NullProtector_ReturnsFail()
    {
        var result = DoubleRodProtectionService.Calculate(null!, LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_SamePosition_ReturnsFail()
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 0), LightningProtectionReliability.P0_995, 5);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_HxNotBelowLowerRod_ReturnsFail()
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 40, 50), LightningProtectionReliability.P0_995, 30);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_HxAboveBothConeHeights_ReturnsFail()
    {
        // h0 = 25.5 for both rods
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 50), LightningProtectionReliability.P0_995, 26);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData(LightningProtectionReliability.NotSpecified)]
    [InlineData(LightningProtectionReliability.P0_990)]
    public void Calculate_ReliabilityWithoutZone_ReturnsFail(LightningProtectionReliability reliability)
    {
        var result = DoubleRodProtectionService.Calculate(Pair(30, 30, 50), reliability, 5);

        Assert.False(result.IsSuccess);
    }

    // -----------------------------------------------------------------------
    // The result has the shape of the SN double rod, so its outline builder accepts it
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(50.0, 10.0)] // DR-2: one common section
    [InlineData(150.0, 36.0)] // DR-4: a section per rod
    public void Calculate_Result_IsAcceptedBySnOutlineBuilder(double distance, double hx)
    {
        var h = distance == 50 ? 30 : 60;
        var calculation = DoubleRodProtectionService.Calculate(Pair(h, h, distance), LightningProtectionReliability.P0_995, hx);

        var outline = LP.Core.Services.ProtectionAreaService.GetDoubleRodProtectionArea(calculation.Result);

        Assert.True(outline.IsSuccess, outline.Message);
        Assert.NotEmpty(outline.Result.Points);
    }
}
