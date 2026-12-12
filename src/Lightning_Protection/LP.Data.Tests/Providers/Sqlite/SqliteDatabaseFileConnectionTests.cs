using LP.Core.Enums;
using LP.Data.Providers.Sqlite;
using Microsoft.Data.Sqlite;

namespace LP.Data.Tests.Providers.Sqlite;

public class SqliteDatabaseFileConnectionTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    private static SqliteDatabaseFileConnection CreateConnection() =>
        new SqliteDatabaseFileConnection(new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault()));

    private string CreateDatabase(string fileName)
    {
        var path = Path.Combine(_folder.Path, fileName);
        var created = new DatabaseConnectionCheck(new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault()))
            .Check(SqliteDatabaseProvider.CreateOptions(path));

        Assert.True(created.IsSuccess, created.Message);

        // Only the connection under test may keep the file open
        SqliteConnection.ClearAllPools();

        return path;
    }

    [Theory]
    [InlineData("catalog.sqlite")]
    [InlineData("catalog.db")]
    public void Check_ExistingSqliteFile_IsConnected(string fileName)
    {
        var path = CreateDatabase(fileName);

        var result = CreateConnection().Check(path);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(DatabaseConnectionState.Connected, result.Result);
    }

    [Fact]
    public void Check_MissingChosenFile_IsNotFoundAndNotCreated()
    {
        var path = Path.Combine(_folder.Path, "Missing", "catalog.sqlite");

        var result = CreateConnection().Check(path);

        Assert.Equal(DatabaseConnectionState.FileNotFound, result.Result);
        Assert.False(File.Exists(path));
        Assert.False(Directory.Exists(Path.GetDirectoryName(path)));
    }

    [Fact]
    public void Check_FileThatIsNotADatabase_FailsAndIsLeftUnchanged()
    {
        var path = Path.Combine(_folder.Path, "notes.db");
        File.WriteAllText(path, "These are not the tables you are looking for, just some plain text in a file.");
        var before = File.ReadAllBytes(path);

        var result = CreateConnection().Check(path);

        Assert.Equal(DatabaseConnectionState.Failed, result.Result);
        Assert.False(string.IsNullOrEmpty(result.Message));
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void Check_NotASqlitePath_Fails()
    {
        var result = CreateConnection().Check(Path.Combine(_folder.Path, "catalog.json"));

        Assert.Equal(DatabaseConnectionState.Failed, result.Result);
    }

    [Fact]
    public void Check_ConnectedFile_IsNotKeptOpen()
    {
        var path = CreateDatabase("catalog.sqlite");

        CreateConnection().Check(path);

        File.Delete(path);
        Assert.False(File.Exists(path));
    }
}
