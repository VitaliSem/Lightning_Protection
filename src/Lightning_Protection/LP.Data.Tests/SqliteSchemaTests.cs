using Microsoft.Data.Sqlite;

namespace LP.Data.Tests;

public class SqliteSchemaTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    // The table of version 1 in a file that has no user_version yet
    private const string UnversionedTable =
        "CREATE TABLE \"lightning_protectors\" (\"id\" TEXT NOT NULL CONSTRAINT \"PK_lightning_protectors\" PRIMARY KEY, " +
        "\"name\" TEXT NOT NULL, \"type\" TEXT NOT NULL, \"height\" REAL NOT NULL, \"description\" TEXT NULL, \"created_at\" TEXT NOT NULL);";

    private SqliteConnection OpenDatabase()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(_folder.Path, "test.sqlite")}");
        connection.Open();

        return connection;
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar();
    }

    [Fact]
    public void Migrate_EmptyDatabase_CreatesTablesAndSetsVersion()
    {
        using var connection = OpenDatabase();

        SqliteSchema.Migrate(connection);

        Assert.Equal((long)SqliteSchema.LatestVersion, Scalar(connection, "PRAGMA user_version;"));
        Assert.Empty(SqliteSchema.FindProblems(connection));
    }

    [Fact]
    public void Migrate_Twice_KeepsRows()
    {
        using var connection = OpenDatabase();
        SqliteSchema.Migrate(connection);
        Execute(connection, "INSERT INTO lightning_protectors VALUES ('A', 'Rod 1', 'Air rod', 30, NULL, '2026-01-01 00:00:00');");

        SqliteSchema.Migrate(connection);

        Assert.Equal(1L, Scalar(connection, "SELECT COUNT(*) FROM lightning_protectors;"));
    }

    [Fact]
    public void Migrate_UnversionedDatabaseWithTable_KeepsRowsAndSetsVersion()
    {
        using var connection = OpenDatabase();
        Execute(connection, UnversionedTable);
        Execute(connection, "INSERT INTO lightning_protectors VALUES ('A', 'Rod 1', 'Air rod', 30, NULL, '2026-01-01 00:00:00');");

        SqliteSchema.Migrate(connection);

        Assert.Equal(1L, Scalar(connection, "SELECT COUNT(*) FROM lightning_protectors;"));
        Assert.Equal((long)SqliteSchema.LatestVersion, Scalar(connection, "PRAGMA user_version;"));
    }

    [Fact]
    public void Migrate_OtherTablesOnly_IsRefusedAndLeavesDatabaseUnchanged()
    {
        using var connection = OpenDatabase();
        Execute(connection, "CREATE TABLE cables (id INTEGER PRIMARY KEY, name TEXT);");

        var error = Assert.Throws<InvalidOperationException>(() => SqliteSchema.Migrate(connection));

        Assert.Contains("lightning_protectors", error.Message);
        Assert.Equal(0L, Scalar(connection, "PRAGMA user_version;"));
        Assert.Equal(0L, Scalar(connection, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'lightning_protectors';"));
    }

    [Fact]
    public void Migrate_NewerVersion_IsRefused()
    {
        using var connection = OpenDatabase();
        Execute(connection, $"PRAGMA user_version = {SqliteSchema.LatestVersion + 1};");

        var error = Assert.Throws<InvalidOperationException>(() => SqliteSchema.Migrate(connection));

        Assert.Contains("newer version", error.Message);
    }

    [Fact]
    public void FindProblems_NewerVersion_ReportsIt()
    {
        using var connection = OpenDatabase();
        Execute(connection, $"PRAGMA user_version = {SqliteSchema.LatestVersion + 1};");

        var problems = SqliteSchema.FindProblems(connection);

        Assert.Contains("newer version", Assert.Single(problems));
    }
}
