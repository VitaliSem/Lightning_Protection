using LP.Core.Enums;
using LP.Data.Providers.Sqlite;
using LP.Data.Repositories;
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

    private static void Execute(string path, string sql)
    {
        using (var connection = new SqliteConnection($"Data Source={path}"))
        {
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        SqliteConnection.ClearAllPools();
    }

    private static List<string> ReadTables(string path)
    {
        var tables = new List<string>();

        using (var connection = new SqliteConnection($"Data Source={path}"))
        {
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        tables.Add(reader.GetString(0));
                }
            }
        }

        SqliteConnection.ClearAllPools();

        return tables;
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
    public void Check_FileWithTheApplicationTables_IsConnected()
    {
        var path = CreateDatabase("catalog.sqlite");
        var stored = new LightningProtectorRecordRepository(
            new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault()), SqliteDatabaseProvider.CreateOptions(path)).Count();
        Assert.True(stored.IsSuccess, stored.Message);
        SqliteConnection.ClearAllPools();

        var result = CreateConnection().Check(path);

        Assert.Equal(DatabaseConnectionState.Connected, result.Result);
    }

    [Fact]
    public void Check_FileWithOtherTablesOnly_IsIncompatibleAndGetsNoTable()
    {
        var path = CreateDatabase("catalog.sqlite");
        Execute(path, "CREATE TABLE cables (id INTEGER PRIMARY KEY, name TEXT);");

        var result = CreateConnection().Check(path);

        Assert.Equal(DatabaseConnectionState.IncompatibleSchema, result.Result);
        Assert.Contains("lightning_protectors", result.Message);
        Assert.Equal(["cables"], ReadTables(path));
    }

    [Fact]
    public void Check_TableWithAMissingColumn_IsIncompatibleAndNamesTheColumn()
    {
        var path = CreateDatabase("catalog.sqlite");
        Execute(path, "CREATE TABLE LIGHTNING_PROTECTORS (id TEXT PRIMARY KEY, name TEXT, type TEXT, height REAL, created_at TEXT);");

        var result = CreateConnection().Check(path);

        Assert.Equal(DatabaseConnectionState.IncompatibleSchema, result.Result);
        Assert.Contains("description", result.Message);
        Assert.DoesNotContain("height", result.Message);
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
