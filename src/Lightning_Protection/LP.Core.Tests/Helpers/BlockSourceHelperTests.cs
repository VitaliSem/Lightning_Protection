using LP.Core.Helpers;
using LP.Core.Models.Settings;

namespace LP.Core.Tests.Helpers;

public class BlockSourceHelperTests
{
    private static BlockSource Source(string path = @"D:\Blocks\lp_symbols.dwg", string name = "LP_ROD_STD", string handle = "1F3A") =>
        new BlockSource { DrawingPath = path, BlockName = name, Handle = handle };

    [Fact]
    public void Validate_FullDrawingPathNameAndHandle_Succeeds()
    {
        Assert.True(BlockSourceHelper.Validate(Source()).IsSuccess);
        Assert.True(BlockSourceHelper.Validate(Source(path: @"D:\Blocks\SYMBOLS.DWG")).IsSuccess);
    }

    [Fact]
    public void Validate_NoSource_Fails()
    {
        Assert.False(BlockSourceHelper.Validate(null!).IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("lp_symbols.dwg")]
    [InlineData(@"D:\Blocks\lp_symbols.dxf")]
    public void Validate_PathNotAFullDrawingPath_Fails(string path)
    {
        Assert.False(BlockSourceHelper.Validate(Source(path: path)).IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("*U3")]
    public void Validate_InvalidBlockName_Fails(string name)
    {
        Assert.False(BlockSourceHelper.Validate(Source(name: name)).IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("XYZ")]
    [InlineData("0")]
    public void Validate_InvalidHandle_Fails(string handle)
    {
        Assert.False(BlockSourceHelper.Validate(Source(handle: handle)).IsSuccess);
    }
}
