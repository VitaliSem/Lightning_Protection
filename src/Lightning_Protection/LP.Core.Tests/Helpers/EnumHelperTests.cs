using LP.Core.Enums;
using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class EnumHelperTests
{
    [Theory]
    [InlineData(ProtectionAreaKind.NotSpecified, "Not specified")]
    [InlineData(ProtectionAreaKind.SingleRod, "Single rod")]
    [InlineData(ProtectionAreaKind.SingleWire, "Single wire")]
    [InlineData(ProtectionAreaKind.DoubleRod, "Double rod")]
    [InlineData(ProtectionAreaKind.DoubleWire, "Double wire")]
    [InlineData(ProtectionAreaKind.Combined, "Combined rods")]
    public void GetDescription_ProtectionAreaKind_ReturnsModelName(ProtectionAreaKind kind, string expected)
    {
        Assert.Equal(expected, EnumHelper.GetDescription(kind));
    }

    [Fact]
    public void GetDescription_WithoutAttribute_ReturnsName()
    {
        Assert.Equal(nameof(CalculationMethod.SN_4_04_03), EnumHelper.GetDescription(CalculationMethod.SN_4_04_03));
    }

    [Fact]
    public void GetDescription_UndefinedValue_ReturnsNumber()
    {
        Assert.Equal("99", EnumHelper.GetDescription((ProtectionAreaKind)99));
    }
}
