using LP.Core.Models.Database;
using LP.Data.Repositories;

namespace LP.Data.Tests.Repositories;

public class LightningProtectorRecordRepositoryFactoryTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    private static LightningProtectorRecordRepositoryFactory CreateFactory() =>
        new LightningProtectorRecordRepositoryFactory(new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault()));

    [Fact]
    public void Open_ExistingFile_GivesItsRecords()
    {
        var path = Path.Combine(_folder.Path, "catalog.sqlite");
        File.WriteAllBytes(path, []);

        var opened = CreateFactory().Open(path);

        Assert.True(opened.IsSuccess, opened.Message);
        var created = opened.Result.Create(new LightningProtectorRecordDto { Name = "Rod 1", Type = "Air rod", HeightM = 30 });
        Assert.True(created.IsSuccess, created.Message);
        Assert.Equal(1, CreateFactory().Open(path).Result.Count().Result);
    }

    [Fact]
    public void Open_MissingChosenFile_FailsWithoutCreatingIt()
    {
        var path = Path.Combine(_folder.Path, "missing.sqlite");

        var opened = CreateFactory().Open(path);

        Assert.False(opened.IsSuccess);
        Assert.Contains("not found", opened.Message);
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative.sqlite")]
    [InlineData("C:\\data\\catalog.txt")]
    public void Open_InvalidPath_Fails(string path)
    {
        Assert.False(CreateFactory().Open(path).IsSuccess);
    }
}
