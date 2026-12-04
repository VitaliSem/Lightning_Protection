using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class ProtectorNumberHelperTests
{
    [Fact]
    public void GetNextNumber_Empty_ReturnsOne()
    {
        Assert.Equal(1, ProtectorNumberHelper.GetNextNumber(Array.Empty<string>()));
    }

    [Fact]
    public void GetNextNumber_Null_ReturnsOne()
    {
        Assert.Equal(1, ProtectorNumberHelper.GetNextNumber(null!));
    }

    [Fact]
    public void GetNextNumber_Unordered_ReturnsMaxPlusOne()
    {
        Assert.Equal(6, ProtectorNumberHelper.GetNextNumber(new[] { "1", "5", "3" }));
    }

    [Fact]
    public void GetNextNumber_InvalidValues_AreIgnored()
    {
        var numbers = new[] { "2", "abc", "", "   ", null!, "-2", "2.5", "0" };

        Assert.Equal(3, ProtectorNumberHelper.GetNextNumber(numbers));
    }

    [Fact]
    public void GetNextNumber_OnlyInvalidValues_ReturnsOne()
    {
        Assert.Equal(1, ProtectorNumberHelper.GetNextNumber(new[] { "x", "-5", "1.5" }));
    }

    [Fact]
    public void GetNextNumber_ValueWithSpaces_IsParsed()
    {
        Assert.Equal(8, ProtectorNumberHelper.GetNextNumber(new[] { " 7 " }));
    }

    [Theory]
    [InlineData("1,2", new[] { 1, 2 })]
    [InlineData(" 3 ; 1  2 ", new[] { 3, 1, 2 })]
    [InlineData("1,2,5-8", new[] { 1, 2, 5, 6, 7, 8 })]
    [InlineData("4-6, 5, 1", new[] { 4, 5, 6, 1 })]
    [InlineData("2-2,3", new[] { 2, 3 })]
    public void Parse_ValidList_ReturnsDistinctNumbersInOrder(string text, int[] expected)
    {
        var result = ProtectorNumberHelper.Parse(text);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(expected, result.Result);
    }

    [Theory]
    [InlineData("1,x")]
    [InlineData("1,0")]
    [InlineData("1,-2")]
    [InlineData("1-")]
    [InlineData("a-3")]
    [InlineData("1.5,2")]
    public void Parse_InvalidItem_ReturnsFail(string text)
    {
        var result = ProtectorNumberHelper.Parse(text);

        Assert.False(result.IsSuccess);
        Assert.Contains("not a", result.Message);
    }

    [Fact]
    public void Parse_ReversedRange_ReturnsFail()
    {
        var result = ProtectorNumberHelper.Parse("3-1");

        Assert.False(result.IsSuccess);
        Assert.Contains("smaller number", result.Message);
    }

    [Fact]
    public void Parse_TooLongRange_ReturnsFail()
    {
        var result = ProtectorNumberHelper.Parse("1-999999999");

        Assert.False(result.IsSuccess);
        Assert.Contains("too long", result.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("5")]
    [InlineData("5,5")]
    [InlineData("5-5")]
    public void Parse_FewerThanTwoNumbers_ReturnsFail(string? text)
    {
        var result = ProtectorNumberHelper.Parse(text!);

        Assert.False(result.IsSuccess);
        Assert.Contains("at least two", result.Message);
    }
}
