using LP.Core.Models.Base;
using Microsoft.Data.Sqlite;

namespace LP.Data;

/// <summary>The application's SQLite database files.</summary>
public static class SqliteDatabase
{
    public static string CreateConnectionString(string path, bool createIfMissing) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = createIfMissing ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite
        }.ToString();

    /// <summary>
    /// Gives a closed connection of a database file; when the file may be created, its folder is created first,
    /// so opening the connection creates the file.
    /// </summary>
    public static SqliteConnection CreateConnection(string path, bool createIfMissing)
    {
        if (createIfMissing)
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        return new SqliteConnection(CreateConnectionString(path, createIfMissing));
    }

    /// <summary>
    /// Gives an open connection of a database file with the application schema of the current version,
    /// bringing an older schema up to date first.
    /// </summary>
    public static OperationResult<SqliteConnection> Open(string path, bool createIfMissing)
    {
        SqliteConnection? connection = null;

        try
        {
            connection = CreateConnection(path, createIfMissing);
            connection.Open();
            SqliteSchema.Migrate(connection);

            return OperationResult<SqliteConnection>.Ok(connection);
        }
        catch (Exception ex)
        {
            connection?.Dispose();

            return OperationResult<SqliteConnection>.Fail($"The database cannot be opened: {ex.GetBaseException().Message}", ex);
        }
    }
}
