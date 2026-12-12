using LP.Core.Constants;
using LP.Data.Providers.Sqlite;
using Microsoft.Data.Sqlite;

namespace LP.Data.Tests.Providers.Sqlite;

public class SqliteDatabaseProviderTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void CreateOptions_Path_SelectsSqliteWithPathAsDataSource()
    {
        var path = Path.Combine(_folder.Path, "Data", "test.sqlite");

        var options = SqliteDatabaseProvider.CreateOptions(path);

        Assert.Equal(DatabaseConstants.Providers.Sqlite, options.Provider);
        var builder = new SqliteConnectionStringBuilder(options.ConnectionString);
        Assert.Equal(path, builder.DataSource);
        Assert.Equal(SqliteOpenMode.ReadWriteCreate, builder.Mode);
    }

    [Fact]
    public void CreateOptions_NotCreatingIfMissing_OpensReadWriteOnly()
    {
        var path = Path.Combine(_folder.Path, "catalog.db");

        var options = SqliteDatabaseProvider.CreateOptions(path, createIfMissing: false);

        var builder = new SqliteConnectionStringBuilder(options.ConnectionString);
        Assert.Equal(path, builder.DataSource);
        Assert.Equal(SqliteOpenMode.ReadWrite, builder.Mode);
    }

    [Fact]
    public void Prepare_MissingFolder_CreatesFolderOnly()
    {
        var dataFolder = Path.Combine(_folder.Path, "Data");
        var path = Path.Combine(dataFolder, "test.sqlite");

        var result = new SqliteDatabaseProvider().Prepare(SqliteDatabaseProvider.CreateOptions(path).ConnectionString);

        Assert.True(result.IsSuccess);
        Assert.True(Directory.Exists(dataFolder));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Prepare_InMemory_ReturnsOk()
    {
        var result = new SqliteDatabaseProvider().Prepare("Data Source=:memory:");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Prepare_NoDataSource_Fails()
    {
        var result = new SqliteDatabaseProvider().Prepare("Mode=ReadWriteCreate");

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Prepare_InvalidConnectionString_Fails()
    {
        var result = new SqliteDatabaseProvider().Prepare("Unknown Keyword=1");

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Exception);
    }
}
