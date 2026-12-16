using LP.Core.Enums;
using LP.Core.Helpers;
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
    public void Create_RD_34_21_122_ReturnsTheRdService()
    {
        var result = LightningProtectionServiceFactory.Create(CalculationMethod.RD_34_21_122);

        Assert.True(result.IsSuccess);
        Assert.IsType<LP.Core.Services.RD_34_21_122.LightningProtectionService>(result.Result);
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
            // a method selected by zone offers only the reliabilities of the zones
            if (option.SelectsZone)
                Assert.All(option.Reliabilities, r => Assert.NotEqual(ProtectionZoneType.NotSpecified, ProtectionZoneHelper.FromReliability(r)));
        }
    }

    [Fact]
    public void CalculationMethodOption_Rd_OffersTheZoneReliabilitiesAndHasNoWindowPage()
    {
        var rd = CalculationMethodOption.All.Single(o => o.Method == CalculationMethod.RD_34_21_122);

        Assert.Equal("RD 34.21.122-87", rd.Name);
        Assert.Equal([LightningProtectionReliability.P0_995, LightningProtectionReliability.P0_950], rd.Reliabilities);
        Assert.True(rd.SelectsZone);
        Assert.False(rd.HasWindowPage);
        Assert.All(CalculationMethodOption.All.Where(o => o.Method != CalculationMethod.RD_34_21_122), o => Assert.False(o.SelectsZone));
        Assert.All(CalculationMethodOption.All.Where(o => o.Method != CalculationMethod.RD_34_21_122), o => Assert.True(o.HasWindowPage));
    }
}
