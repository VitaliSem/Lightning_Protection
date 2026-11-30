using LP.Core.Enums;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Services.SN_4_04_03;

namespace LP.Core.Tests.Services.SN_4_04_03;

public class LightningProtectionServiceTests
{
    private readonly LightningProtectionService _service = new();

    private static SingleRodLightningProtector MakeProtector(double height) =>
        new SingleRodLightningProtector(new Point3D(10, 20, 0), height);

    [Fact]
    public void GetSingleRodProtectionArea_DocumentExample_ReturnsCircleWithRadius14()
    {
        // Section 10 of the SN 4.04.03 document: h = 30 m, P = 0.990, hx = 10 m -> rx = 14.0 m
        var result = _service.GetSingleRodProtectionArea(MakeProtector(30), LightningProtectionReliability.P0_990, 10);

        Assert.True(result.IsSuccess);
        var point = Assert.Single(result.Result.Points);
        Assert.Equal(14.0, point.Radius!.Value, 9);
        Assert.Equal(10, point.Point.X);
        Assert.Equal(20, point.Point.Y);
        Assert.True(point.IsLastPoint);
    }

    [Theory]
    [InlineData(24.0)]  // hx = h0 = 0.8 * 30
    [InlineData(27.0)]  // h0 < hx < h
    public void GetSingleRodProtectionArea_HxNotBelowConeHeight_ReturnsFail(double hx)
    {
        var result = _service.GetSingleRodProtectionArea(MakeProtector(30), LightningProtectionReliability.P0_990, hx);

        Assert.False(result.IsSuccess);
        Assert.Contains("no protection area", result.Message);
    }

    [Fact]
    public void GetSingleRodProtectionArea_InvalidHeight_ReturnsCalculationFail()
    {
        var result = _service.GetSingleRodProtectionArea(MakeProtector(151), LightningProtectionReliability.P0_990, 0);

        Assert.False(result.IsSuccess);
        Assert.Contains("150", result.Message);
    }
}
