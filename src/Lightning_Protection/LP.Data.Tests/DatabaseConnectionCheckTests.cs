using LP.Core.Models.Database;
using LP.Data.Providers.Sqlite;

namespace LP.Data.Tests;

public class DatabaseConnectionCheckTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    private static DatabaseConnectionCheck CreateCheck() =>
        new DatabaseConnectionCheck(new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault()));

    [Fact]
    public void Check_NewSqliteFile_CreatesDatabase()
    {
        var path = Path.Combine(_folder.Path, "Data", "test.sqlite");

        var result = CreateCheck().Check(SqliteDatabaseProvider.CreateOptions(path));

        Assert.True(result.IsSuccess, result.Message);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Check_ExistingSqliteFile_OpensAgain()
    {
        var options = SqliteDatabaseProvider.CreateOptions(Path.Combine(_folder.Path, "test.sqlite"));
        CreateCheck().Check(options);

        var result = CreateCheck().Check(options);

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public void Check_SettingsFileNearby_LeavesItUnchanged()
    {
        var settingsPath = Path.Combine(_folder.Path, "settings.json");
        File.WriteAllText(settingsPath, "{ \"schemaVersion\": 1 }");
        var before = File.ReadAllBytes(settingsPath);

        var result = CreateCheck().Check(SqliteDatabaseProvider.CreateOptions(Path.Combine(_folder.Path, "Data", "test.sqlite")));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(before, File.ReadAllBytes(settingsPath));
        Assert.Equal(new[] { settingsPath }, Directory.GetFiles(_folder.Path));
    }

    [Fact]
    public void Check_UnknownProvider_Fails()
    {
        var result = CreateCheck().Check(new DatabaseOptions("PostgreSql", "Host=localhost"));

        Assert.False(result.IsSuccess);
    }
}
