using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services.RD_34_21_122;

namespace LP.Core.Tests.Services.RD_34_21_122;

public class SingleRodProtectionServiceTests
{
    // the control cases give values with 4 decimals
    private const double Tolerance = 1e-4;

    private static SingleRodLightningProtector Rod(double h) => new(new Point3D(10, 20, 0), h);

    // -----------------------------------------------------------------------
    // Control cases (RD_34.21.122-87_calculation_test_cases.md, section 4)
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(25.0, LightningProtectionReliability.P0_995, 0.0, 21.25, 26.25, 26.25)]           // SR-1
    [InlineData(142.0 - 2.0, LightningProtectionReliability.P0_950, 40.0, 128.8, 210.0, 144.7826)] // SR-2
    [InlineData(45.0 + 5.0, LightningProtectionReliability.P0_995, 12.0, 42.5, 50.0, 35.8824)]     // SR-3
    [InlineData(18.0 + 2.0, LightningProtectionReliability.P0_950, 5.0, 18.4, 30.0, 21.8478)]      // SR-4
    [InlineData(203.5 - 3.5, LightningProtectionReliability.P0_995, 30.0, 153.0, 142.0, 123.0)]    // SR-5
    public void Calculate_ControlCase_ReturnsDocumentedValues(
        double h, LightningProtectionReliability reliability, double hx, double expectedH0, double expectedR0, double expectedRx)
    {
        var result = SingleRodProtectionService.Calculate(Rod(h), reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expectedH0, SingleRodProtectionService.CalculateConeHeight(h, reliability), Tolerance);
        Assert.Equal(expectedR0, SingleRodProtectionService.CalculateConeBaseRadius(h, reliability), Tolerance);
        Assert.Equal(expectedRx, result.Result.Radius, Tolerance);
    }

    [Fact]
    public void Calculate_KeepsTheProtectorPositionAsCenter()
    {
        var result = SingleRodProtectionService.Calculate(Rod(30), LightningProtectionReliability.P0_995, 5);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(10, result.Result.Center.X);
        Assert.Equal(20, result.Result.Center.Y);
    }

    // -----------------------------------------------------------------------
    // Height ranges: item 1.1 up to 150 m, item 1.2 from 150 to 600 m
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(LightningProtectionReliability.P0_995, 127.5, 120.0)]
    [InlineData(LightningProtectionReliability.P0_950, 138.0, 225.0)]
    public void ConeParameters_At150m_MatchOnBothSidesOfTheRangeBoundary(
        LightningProtectionReliability reliability, double expectedH0, double expectedR0)
    {
        Assert.Equal(expectedH0, SingleRodProtectionService.CalculateConeHeight(150, reliability), Tolerance);
        Assert.Equal(expectedR0, SingleRodProtectionService.CalculateConeBaseRadius(150, reliability), Tolerance);
        Assert.Equal(expectedH0, SingleRodProtectionService.CalculateConeHeight(150 + 1e-9, reliability), Tolerance);
        Assert.Equal(expectedR0, SingleRodProtectionService.CalculateConeBaseRadius(150 + 1e-9, reliability), Tolerance);
    }

    [Fact]
    public void Calculate_ZoneAAbove150m_UsesThePrintedRxFormula()
    {
        // item 1.2 as printed: rx = h0 - hx (the general form r0 * (h0 - hx) / h0 would give 114.1569 for SR-5)
        var result = SingleRodProtectionService.Calculate(Rod(200), LightningProtectionReliability.P0_995, 30);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(153 - 30, result.Result.Radius, Tolerance);
    }

    [Fact]
    public void Calculate_ZoneBAbove150m_UsesTheGeneralRxFormula()
    {
        // h0 = (0.92 - 0.8e-3 * 50) * 200 = 176, r0 = 225: rx = 225 - 225 * 30 / 176
        var result = SingleRodProtectionService.Calculate(Rod(200), LightningProtectionReliability.P0_950, 30);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(225 - 225 * 30 / 176.0, result.Result.Radius, Tolerance);
    }

    [Fact]
    public void Calculate_HeightJustBelow600m_ReturnsSuccess()
    {
        var result = SingleRodProtectionService.Calculate(Rod(599.9), LightningProtectionReliability.P0_950, 10);

        Assert.True(result.IsSuccess, result.Message);
        Assert.True(result.Result.Radius > 0);
    }

    [Theory]
    [InlineData(LightningProtectionReliability.P0_995)]
    [InlineData(LightningProtectionReliability.P0_950)]
    public void Calculate_HxEqualToConeHeight_ReturnsZeroRadius(LightningProtectionReliability reliability)
    {
        var h0 = SingleRodProtectionService.CalculateConeHeight(40, reliability);

        var result = SingleRodProtectionService.Calculate(Rod(40), reliability, h0);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0, result.Result.Radius);
    }

    // -----------------------------------------------------------------------
    // Negative checks (section 9)
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_N1_HxAboveConeHeight_GivesNoArea()
    {
        // h0 = 0.85 * 25 = 21.25 <= hx = 22
        var result = SingleRodProtectionService.Calculate(Rod(25), LightningProtectionReliability.P0_995, 22);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0, result.Result.Radius);
    }

    [Theory]
    [InlineData(650.0)] // N-2
    [InlineData(600.0)]
    public void Calculate_N2_HeightNotBelow600m_ReturnsFail(double h)
    {
        var result = SingleRodProtectionService.Calculate(Rod(h), LightningProtectionReliability.P0_995, 10);

        Assert.False(result.IsSuccess);
        Assert.Contains("600", result.Message);
    }

    [Fact]
    public void Calculate_N6_NegativeCalculationHeight_ReturnsFail()
    {
        // H = 4, base height -5: h = -1
        var result = SingleRodProtectionService.Calculate(Rod(4.0 - 5.0), LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    // -----------------------------------------------------------------------
    // Input validation
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_NullProtector_ReturnsFail()
    {
        var result = SingleRodProtectionService.Calculate(null!, LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_NegativeHx_ReturnsFail()
    {
        var result = SingleRodProtectionService.Calculate(Rod(30), LightningProtectionReliability.P0_995, -1);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_HxEqualToHeight_ReturnsFail()
    {
        var result = SingleRodProtectionService.Calculate(Rod(30), LightningProtectionReliability.P0_950, 30);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData(LightningProtectionReliability.NotSpecified)]
    [InlineData(LightningProtectionReliability.P0_990)]
    public void Calculate_ReliabilityWithoutZone_ReturnsFail(LightningProtectionReliability reliability)
    {
        var result = SingleRodProtectionService.Calculate(Rod(30), reliability, 5);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Exception);
    }
}
