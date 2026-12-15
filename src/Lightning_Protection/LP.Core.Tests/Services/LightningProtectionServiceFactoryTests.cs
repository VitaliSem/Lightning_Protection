using LP.Core.Enums;
using LP.Core.Models.Calculation;
using LP.Core.Services;

namespace LP.Core.Tests.Services;

public class LightningProtectionServiceFactoryTests
{
    [Fact]
    public void Create_SN_4_04_03_ReturnsService()
    {
        var result = LightningProtectionServiceFactory.Create(CalculationMethod.SN_4_04_03);

        Assert.True(result.IsSuccess);
        Assert.IsType<LP.Core.Services.SN_4_04_03.LightningProtectionService>(result.Result);
    }

    [Fact]
    public void Create_SO_153_34_21_122_ReturnsTheSnService()
    {
        var result = LightningProtectionServiceFactory.Create(CalculationMethod.SO_153_34_21_122);

        Assert.True(result.IsSuccess);
        Assert.IsType<LP.Core.Services.SN_4_04_03.LightningProtectionService>(result.Result);
    }

    [Fact]
    public void Create_UnknownMethod_ReturnsFail()
    {
        var result = LightningProtectionServiceFactory.Create((CalculationMethod)999);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public void Create_NotSpecified_ReturnsFail()
    {
        var result = LightningProtectionServiceFactory.Create(CalculationMethod.NotSpecified);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void CalculationMethodOption_All_NoMethodOrReliabilityIsNotSpecified()
    {
        Assert.DoesNotContain(CalculationMethodOption.All, o => o.Method == CalculationMethod.NotSpecified);
        Assert.All(CalculationMethodOption.All,
            o => Assert.DoesNotContain(LightningProtectionReliability.NotSpecified, o.Reliabilities));
    }

    [Fact]
    public void CalculationMethodOption_All_EveryMethodIsSupportedByFactory()
    {
        Assert.NotEmpty(CalculationMethodOption.All);

        foreach (var option in CalculationMethodOption.All)
        {
            Assert.True(LightningProtectionServiceFactory.Create(option.Method).IsSuccess);
            Assert.NotEmpty(option.Reliabilities);
        }
    }
}
