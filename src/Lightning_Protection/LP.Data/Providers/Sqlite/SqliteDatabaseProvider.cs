using LP.Core.Constants;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LP.Data.Providers.Sqlite;

public class SqliteDatabaseProvider : IDatabaseProvider
{
    private const string InMemoryDataSource = ":memory:";

    public string Name => DatabaseConstants.Providers.Sqlite;

    public static DatabaseOptions CreateOptions(string path) => CreateOptions(path, createIfMissing: true);

    public static DatabaseOptions CreateOptions(string path, bool createIfMissing)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = createIfMissing ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite
        }.ToString();

        return new DatabaseOptions(DatabaseConstants.Providers.Sqlite, connectionString);
    }

    public OperationResult<bool> Prepare(string connectionString)
    {
        try
        {
            var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;

            if (string.IsNullOrWhiteSpace(dataSource))
                return OperationResult<bool>.Fail("The SQLite connection string has no data source.");

            if (dataSource == InMemoryDataSource)
                return OperationResult<bool>.Ok(true);

            var folder = Path.GetDirectoryName(Path.GetFullPath(dataSource));

            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            return OperationResult<bool>.Ok(true);
        }
        catch (Exception ex)
            when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return OperationResult<bool>.Fail($"The SQLite database folder cannot be prepared: {ex.Message}", ex);
        }
    }

    public void Configure(DbContextOptionsBuilder builder, string connectionString) => builder.UseSqlite(connectionString);
}
