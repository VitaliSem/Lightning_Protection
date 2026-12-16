using LP.Core.Enums;
using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class ProtectionZoneHelperTests
{
    [Theory]
    [InlineData(ProtectionZoneType.A, LightningProtectionReliability.P0_995)]
    [InlineData(ProtectionZoneType.B, LightningProtectionReliability.P0_950)]
    public void ToReliability_AndBack_MatchTheZone(ProtectionZoneType zone, LightningProtectionReliability reliability)
    {
        Assert.Equal(reliability, ProtectionZoneHelper.ToReliability(zone));
        Assert.Equal(zone, ProtectionZoneHelper.FromReliability(reliability));
    }

    [Theory]
    [InlineData(LightningProtectionReliability.NotSpecified)]
    [InlineData(LightningProtectionReliability.P0_900)]
    [InlineData(LightningProtectionReliability.P0_990)]
    [InlineData(LightningProtectionReliability.P0_999)]
    public void FromReliability_NoZone_ReturnsNotSpecified(LightningProtectionReliability reliability)
    {
        Assert.Equal(ProtectionZoneType.NotSpecified, ProtectionZoneHelper.FromReliability(reliability));
    }

    [Fact]
    public void ToReliability_NotSpecified_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProtectionZoneHelper.ToReliability(ProtectionZoneType.NotSpecified));
    }
}
