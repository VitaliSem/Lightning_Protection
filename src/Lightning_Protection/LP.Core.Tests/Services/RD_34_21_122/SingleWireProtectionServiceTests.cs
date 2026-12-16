using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Services.RD_34_21_122;

namespace LP.Core.Tests.Services.RD_34_21_122;

public class SingleWireProtectionServiceTests
{
    // the control cases give values with 4 decimals
    private const double Tolerance = 1e-4;

    private static SingleWireLightningProtector Wire(double x1, double y1, double h1, double x2, double y2, double h2) =>
        new(new Point3D(x1, y1, 0), h1, new Point3D(x2, y2, 0), h2);

    // -----------------------------------------------------------------------
    // Control cases (RD_34.21.122-87_calculation_test_cases.md, section 5); heights are support heights
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(0.0, 0.0, 27.0, 60.0, 0.0, 27.0, LightningProtectionReliability.P0_995, 8.0, 20.0699, 20.0699)]                  // SW-1
    [InlineData(100.0, 100.0, 33.5 - 1.5, 164.0, 148.0, 26.0, LightningProtectionReliability.P0_950, 10.0, 32.5217, 22.3217)]    // SW-2
    [InlineData(0.0, 0.0, 53.0, 0.0, 120.0, 53.0, LightningProtectionReliability.P0_995, 15.0, 39.6324, 39.6324)]                // SW-3
    [InlineData(10.0, 20.0, 22.0, 50.0, 20.0, 22.0, LightningProtectionReliability.P0_950, 6.0, 22.9130, 22.9130)]               // SW-4
    [InlineData(0.0, 0.0, 115.0 - 2.0, 112.0, -84.0, 107.0 + 1.0, LightningProtectionReliability.P0_995, 30.0, 80.3088, 75.8051)] // SW-5
    public void Calculate_ControlCase_ReturnsDocumentedRadii(
        double x1, double y1, double h1, double x2, double y2, double h2,
        LightningProtectionReliability reliability, double hx, double expectedRx1, double expectedRx2)
    {
        var result = SingleWireProtectionService.Calculate(Wire(x1, y1, h1, x2, y2, h2), reliability, hx);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expectedRx1, result.Result.Radius1, Tolerance);
        Assert.Equal(expectedRx2, result.Result.Radius2, Tolerance);
        Assert.Equal(x1, result.Result.PinPoint1.X);
        Assert.Equal(y2, result.Result.PinPoint2.Y);
    }

    [Theory]
    [InlineData(25.0, LightningProtectionReliability.P0_995, 21.25, 32.1875)]   // SW-1
    [InlineData(30.0, LightningProtectionReliability.P0_950, 27.6, 51.0)]       // SW-2, point A
    [InlineData(105.0, LightningProtectionReliability.P0_995, 89.25, 114.1875)] // SW-5, point B
    public void ConeParameters_ControlCase_ReturnDocumentedValues(
        double h, LightningProtectionReliability reliability, double expectedH0, double expectedR0)
    {
        Assert.Equal(expectedH0, SingleWireProtectionService.CalculateConeHeight(h, reliability), Tolerance);
        Assert.Equal(expectedR0, SingleWireProtectionService.CalculateConeBaseRadius(h, reliability), Tolerance);
    }

    // -----------------------------------------------------------------------
    // Sag correction of the span (item 4)
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(60.0, 2.0)]    // SW-1
    [InlineData(119.99, 2.0)]
    [InlineData(120.0, 3.0)]   // SW-3
    [InlineData(140.0, 3.0)]   // SW-5
    [InlineData(149.99, 3.0)]
    public void CalculateSagCorrection_Span_ReturnsDocumentedCorrection(double span, double expected)
    {
        Assert.Equal(expected, SingleWireProtectionService.CalculateSagCorrection(span));
    }

    [Fact]
    public void Calculate_SpanJustBelow120m_SubtractsTwoMetres()
    {
        // wire h = 25 at both ends, zone A: rx = 32.1875 * (21.25 - 8) / 21.25
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 27, 119.99, 0, 27), LightningProtectionReliability.P0_995, 8);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(20.0699, result.Result.Radius1, Tolerance);
    }

    [Fact]
    public void Calculate_Span120m_SubtractsThreeMetres()
    {
        // wire h = 24 at both ends, zone A: h0 = 20.4, r0 = 30.96, rx = 30.96 * (20.4 - 8) / 20.4
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 27, 120, 0, 27), LightningProtectionReliability.P0_995, 8);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(30.96 * 12.4 / 20.4, result.Result.Radius1, Tolerance);
    }

    [Theory]
    [InlineData(150.0)]
    [InlineData(160.0)] // N-5
    public void Calculate_N5_SpanNotBelow150m_ReturnsFail(double span)
    {
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 30, span, 0, 30), LightningProtectionReliability.P0_995, 5);

        Assert.False(result.IsSuccess);
        Assert.Contains("150", result.Message);
    }

    // -----------------------------------------------------------------------
    // Input validation
    // -----------------------------------------------------------------------

    [Fact]
    public void Calculate_NullProtector_ReturnsFail()
    {
        var result = SingleWireProtectionService.Calculate(null!, LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_SamePinPoints_ReturnsFail()
    {
        var result = SingleWireProtectionService.Calculate(Wire(5, 5, 30, 5, 5, 30), LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_SupportNotAboveSag_ReturnsFail()
    {
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 2, 60, 0, 30), LightningProtectionReliability.P0_995, 0);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_WireAbove150m_ReturnsFail()
    {
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 160, 60, 0, 160), LightningProtectionReliability.P0_950, 10);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_HxEqualToWireHeight_ReturnsFail()
    {
        // wire heights 30 and 10
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 32, 60, 0, 12), LightningProtectionReliability.P0_995, 10);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Calculate_HxAboveConeHeightAtOneEnd_ReturnsFail()
    {
        // wire heights 30 and 10, zone A: h0 = 25.5 and 8.5 <= hx = 9
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 32, 60, 0, 12), LightningProtectionReliability.P0_995, 9);

        Assert.False(result.IsSuccess);
        Assert.Contains("pinning point 2", result.Message);
    }

    [Theory]
    [InlineData(LightningProtectionReliability.NotSpecified)]
    [InlineData(LightningProtectionReliability.P0_990)]
    public void Calculate_ReliabilityWithoutZone_ReturnsFail(LightningProtectionReliability reliability)
    {
        var result = SingleWireProtectionService.Calculate(Wire(0, 0, 30, 60, 0, 30), reliability, 5);

        Assert.False(result.IsSuccess);
    }
}
