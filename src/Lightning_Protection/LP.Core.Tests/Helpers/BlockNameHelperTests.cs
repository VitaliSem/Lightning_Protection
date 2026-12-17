using LP.Core.Enums;
using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class BlockNameHelperTests
{
    [Theory]
    [InlineData("LP_ROD_DEFAULT")]
    [InlineData("Молниеприёмник")]
    [InlineData("A-B.C 1")]
    [InlineData("0")]
    public void Check_ValidName_ReturnsNone(string name)
    {
        Assert.Equal(BlockNameError.None, BlockNameHelper.Check(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Check_EmptyName_ReturnsEmpty(string? name)
    {
        Assert.Equal(BlockNameError.Empty, BlockNameHelper.Check(name!));
    }

    [Theory]
    [InlineData(" LP")]
    [InlineData("LP ")]
    public void Check_EdgeSpaces_ReturnsEdgeSpaces(string name)
    {
        Assert.Equal(BlockNameError.EdgeSpaces, BlockNameHelper.Check(name));
    }

    [Fact]
    public void Check_LongerThanAutoCadAllows_ReturnsTooLong()
    {
        Assert.Equal(BlockNameError.TooLong, BlockNameHelper.Check(new string('A', 256)));
        Assert.Equal(BlockNameError.None, BlockNameHelper.Check(new string('A', 255)));
    }

    [Theory]
    [InlineData("A<B")]
    [InlineData("A/B")]
    [InlineData("A|B")]
    [InlineData("A=B")]
    [InlineData("A`B")]
    public void Check_CharacterAutoCadRefuses_ReturnsInvalidCharacters(string name)
    {
        Assert.Equal(BlockNameError.InvalidCharacters, BlockNameHelper.Check(name));
    }

    [Theory]
    [InlineData("*U12")]
    [InlineData("*Model_Space")]
    public void Check_AnonymousName_ReturnsAnonymous(string name)
    {
        Assert.Equal(BlockNameError.Anonymous, BlockNameHelper.Check(name));
    }

    [Fact]
    public void Describe_EveryError_HasAText()
    {
        foreach (BlockNameError error in Enum.GetValues(typeof(BlockNameError)))
            Assert.False(string.IsNullOrWhiteSpace(BlockNameHelper.Describe(error)));
    }
}
