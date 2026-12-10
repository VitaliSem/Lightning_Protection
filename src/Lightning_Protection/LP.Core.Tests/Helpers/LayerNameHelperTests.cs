using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Settings;

namespace LP.Core.Tests.Helpers;

public class LayerNameHelperTests
{
    [Theory]
    [InlineData("LP_RODS")]
    [InlineData("Зоны защиты")]
    [InlineData("A-B.C")]
    public void Check_ValidName_ReturnsNone(string name)
    {
        Assert.Equal(LayerNameError.None, LayerNameHelper.Check(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Check_EmptyName_ReturnsEmpty(string? name)
    {
        Assert.Equal(LayerNameError.Empty, LayerNameHelper.Check(name!));
    }

    [Theory]
    [InlineData(" LP")]
    [InlineData("LP ")]
    public void Check_EdgeSpaces_ReturnsEdgeSpaces(string name)
    {
        Assert.Equal(LayerNameError.EdgeSpaces, LayerNameHelper.Check(name));
    }

    [Fact]
    public void Check_LongerThanAutoCadAllows_ReturnsTooLong()
    {
        Assert.Equal(LayerNameError.TooLong, LayerNameHelper.Check(new string('A', 256)));
        Assert.Equal(LayerNameError.None, LayerNameHelper.Check(new string('A', 255)));
    }

    [Theory]
    [InlineData("A<B")]
    [InlineData("A>B")]
    [InlineData("A/B")]
    [InlineData("A\\B")]
    [InlineData("A\"B")]
    [InlineData("A:B")]
    [InlineData("A;B")]
    [InlineData("A?B")]
    [InlineData("A*B")]
    [InlineData("A|B")]
    [InlineData("A,B")]
    [InlineData("A=B")]
    [InlineData("A`B")]
    public void Check_ForbiddenCharacter_ReturnsInvalidCharacters(string name)
    {
        Assert.Equal(LayerNameError.InvalidCharacters, LayerNameHelper.Check(name));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("DEFPOINTS")]
    public void Check_LayerOfAutoCad_ReturnsReserved(string name)
    {
        Assert.Equal(LayerNameError.Reserved, LayerNameHelper.Check(name));
    }

    [Fact]
    public void FindDuplicates_ReturnsEveryLayerOfARepeatedNameIgnoringCase()
    {
        var layers = new Dictionary<BuildingLayer, string>
        {
            [BuildingLayer.ActiveProtectors] = "RODS",
            [BuildingLayer.InactiveProtectors] = "rods",
            [BuildingLayer.ProtectionAreas] = "ZONES",
            [BuildingLayer.ProtectionAreaLabels] = "",
        };

        var duplicates = LayerNameHelper.FindDuplicates(layers);

        Assert.Equal([BuildingLayer.ActiveProtectors, BuildingLayer.InactiveProtectors], duplicates.OrderBy(l => l));
    }

    [Fact]
    public void Validate_Defaults_Succeeds()
    {
        Assert.True(LayerNameHelper.Validate(ApplicationSettings.CreateDefault()).IsSuccess);
    }

    [Fact]
    public void Validate_RepeatedName_FailsNamingIt()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.ProtectionAreaLabelsLayer = settings.ProtectionAreasLayer;

        var result = LayerNameHelper.Validate(settings);

        Assert.False(result.IsSuccess);
        Assert.Contains(settings.ProtectionAreasLayer, result.Message);
    }
}
