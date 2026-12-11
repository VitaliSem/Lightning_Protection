using LP.Core.Models.Database;
using LP.Core.Services;

namespace LP.Core.Tests.Services;

public class LightningProtectorRecordServiceTests
{
    private static LightningProtectorRecordDto CreateDto(string? name = "Rod 1", string? type = "Air rod", string? description = null,
        double heightM = 30) =>
        new LightningProtectorRecordDto { Name = name!, Type = type!, HeightM = heightM, Description = description! };

    [Theory]
    [InlineData(0.01)]
    [InlineData(150)]
    public void Validate_HeightInRange_Succeeds(double heightM)
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(heightM: heightM));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(heightM, result.Result.HeightM);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(150.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Validate_HeightOutOfRange_Fails(double heightM)
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(heightM: heightM));

        Assert.False(result.IsSuccess);
        Assert.Contains("height", result.Message);
    }

    [Fact]
    public void Validate_ValidValues_ReturnsTrimmedValues()
    {
        var result = LightningProtectorRecordService.Validate(CreateDto("  Rod 1 ", " Air rod ", " On the roof "));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("Rod 1", result.Result.Name);
        Assert.Equal("Air rod", result.Result.Type);
        Assert.Equal("On the roof", result.Result.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankDescription_ReturnsNoDescription(string? description)
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(description: description));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Null(result.Result.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankName_Fails(string? name)
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(name: name));

        Assert.False(result.IsSuccess);
        Assert.Contains("Name", result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankType_Fails(string? type)
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(type: type));

        Assert.False(result.IsSuccess);
        Assert.Contains("Type", result.Message);
    }

    [Fact]
    public void Validate_NameAtMaxLength_Succeeds()
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(name: new string('a', LightningProtectorRecordService.MaxNameLength)));

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public void Validate_NameTooLong_Fails()
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(name: new string('a', LightningProtectorRecordService.MaxNameLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Contains("Name", result.Message);
    }

    [Fact]
    public void Validate_TypeTooLong_Fails()
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(type: new string('a', LightningProtectorRecordService.MaxTypeLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Contains("Type", result.Message);
    }

    [Fact]
    public void Validate_DescriptionTooLong_Fails()
    {
        var result = LightningProtectorRecordService.Validate(CreateDto(description: new string('a', LightningProtectorRecordService.MaxDescriptionLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Contains("Description", result.Message);
    }

    [Fact]
    public void Validate_NoValues_Fails()
    {
        var result = LightningProtectorRecordService.Validate(null!);

        Assert.False(result.IsSuccess);
    }
}
