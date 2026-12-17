using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class HandleHelperTests
{
    [Theory]
    [InlineData("1F3A", 0x1F3A)]
    [InlineData("ff", 0xFF)]
    public void TryParse_HexText_ReturnsItsValue(string handle, long expected)
    {
        Assert.True(HandleHelper.TryParse(handle, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("XYZ")]
    [InlineData("0")]
    public void TryParse_NotAHandle_ReturnsFalse(string? handle)
    {
        Assert.False(HandleHelper.TryParse(handle!, out _));
    }
}
