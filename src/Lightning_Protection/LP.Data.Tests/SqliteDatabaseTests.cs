using System.Data;
using Microsoft.Data.Sqlite;

namespace LP.Data.Tests;

public class SqliteDatabaseTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void CreateConnectionString_CreatingIfMissing_OpensReadWriteCreate()
    {
        var path = Path.Combine(_folder.Path, "Data", "test.sqlite");

        var builder = new SqliteConnectionStringBuilder(SqliteDatabase.CreateConnectionString(path, createIfMissing: true));

        Assert.Equal(path, builder.DataSource);
        Assert.Equal(SqliteOpenMode.ReadWriteCreate, builder.Mode);
    }

    [Fact]
    public void CreateConnectionString_NotCreatingIfMissing_OpensReadWriteOnly()
    {
        var path = Path.Combine(_folder.Path, "catalog.db");

        var builder = new SqliteConnectionStringBuilder(SqliteDatabase.CreateConnectionString(path, createIfMissing: false));

        Assert.Equal(path, builder.DataSource);
        Assert.Equal(SqliteOpenMode.ReadWrite, builder.Mode);
    }

    [Fact]
    public void CreateConnection_CreatingIfMissing_CreatesFolderOnly()
    {
        var dataFolder = Path.Combine(_folder.Path, "Data");
        var path = Path.Combine(dataFolder, "test.sqlite");

        using var connection = SqliteDatabase.CreateConnection(path, createIfMissing: true);

        Assert.True(Directory.Exists(dataFolder));
        Assert.False(File.Exists(path));
        Assert.Equal(ConnectionState.Closed, connection.State);
    }

    [Fact]
    public void CreateConnection_NotCreatingIfMissing_LeavesFolderMissing()
    {
        var dataFolder = Path.Combine(_folder.Path, "Data");

        using var connection = SqliteDatabase.CreateConnection(Path.Combine(dataFolder, "test.sqlite"), createIfMissing: false);

        Assert.False(Directory.Exists(dataFolder));
    }

    [Fact]
    public void Open_NewFile_CreatesItWithCurrentSchema()
    {
        var path = Path.Combine(_folder.Path, "Data", "test.sqlite");

        var result = SqliteDatabase.Open(path, createIfMissing: true);

        Assert.True(result.IsSuccess, result.Message);
        using var connection = result.Result;
        Assert.Equal(ConnectionState.Open, connection.State);
        Assert.True(File.Exists(path));
        Assert.Empty(SqliteSchema.FindProblems(connection));
    }

    [Fact]
    public void Open_SettingsFileNearby_LeavesItUnchanged()
    {
        var settingsPath = Path.Combine(_folder.Path, "settings.json");
        File.WriteAllText(settingsPath, "{ \"schemaVersion\": 1 }");
        var before = File.ReadAllBytes(settingsPath);

        var result = SqliteDatabase.Open(Path.Combine(_folder.Path, "Data", "test.sqlite"), createIfMissing: true);

        Assert.True(result.IsSuccess, result.Message);
        result.Result.Dispose();
        Assert.Equal(before, File.ReadAllBytes(settingsPath));
        Assert.Equal(new[] { settingsPath }, Directory.GetFiles(_folder.Path));
    }

    [Fact]
    public void Open_MissingFileNotToBeCreated_Fails()
    {
        var path = Path.Combine(_folder.Path, "missing.sqlite");

        var result = SqliteDatabase.Open(path, createIfMissing: false);

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Open_FileThatIsNotADatabase_Fails()
    {
        var path = Path.Combine(_folder.Path, "notes.db");
        File.WriteAllText(path, "These are not the tables you are looking for, just some plain text in a file.");

        var result = SqliteDatabase.Open(path, createIfMissing: false);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Exception);
    }
}
