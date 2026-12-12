using LP.Core.Constants;
using LP.Data.Constants;
using Microsoft.Data.Sqlite;

namespace LP.Data;

/// <summary>
/// The application schema of a SQLite database: the migrations that build it, numbered by the database's <c>user_version</c>,
/// and the tables and columns of the current version.
/// </summary>
public static class SqliteSchema
{
    // Each script brings the schema from its index to the next version; append new ones, never change or reorder applied ones
    private static readonly string[] Migrations =
    [
        SqlConstants.Migrations.V1CreateLightningProtectors
    ];

    public static int LatestVersion => Migrations.Length;

    public static IReadOnlyDictionary<string, string[]> Tables { get; } = new Dictionary<string, string[]>
    {
        [DatabaseConstants.Tables.LightningProtectors] = DatabaseConstants.Columns.LightningProtectors.All
    };

    /// <summary>
    /// Runs in one transaction the migrations the database has not had yet. A database the application did not make
    /// (other tables but none of its own) or one made by a newer version is refused and left unchanged.
    /// </summary>
    public static void Migrate(SqliteConnection connection)
    {
        if (ReadVersion(connection) == LatestVersion)
            return;

        using var transaction = connection.BeginTransaction();

        // Read again inside the transaction, another process may have migrated the file meanwhile
        var version = ReadVersion(connection, transaction);

        if (version > LatestVersion)
            throw new InvalidOperationException(NewerVersion(version));

        if (version == 0)
        {
            var tables = ReadNames(connection, transaction, SqlConstants.Schema.SelectTables, 0);

            if (tables.Count > 0 && !tables.Contains(DatabaseConstants.Tables.LightningProtectors))
                throw new InvalidOperationException(NoApplicationTable(DatabaseConstants.Tables.LightningProtectors));
        }

        for (var i = version; i < Migrations.Length; i++)
            Execute(connection, transaction, Migrations[i]);

        Execute(connection, transaction, string.Format(SqlConstants.Schema.SetVersion, LatestVersion));
        transaction.Commit();
    }

    /// <summary>
    /// Compares an open database with the application schema without changing it: an empty database fits,
    /// one with tables fits when it has every table and column of the current version (extra ones are allowed).
    /// </summary>
    public static List<string> FindProblems(SqliteConnection connection)
    {
        var problems = new List<string>();
        var version = ReadVersion(connection);

        if (version > LatestVersion)
        {
            problems.Add(NewerVersion(version));
            return problems;
        }

        var tables = ReadNames(connection, null, SqlConstants.Schema.SelectTables, 0);

        if (tables.Count == 0)
            return problems;

        foreach (var table in Tables)
        {
            if (!tables.Contains(table.Key))
            {
                problems.Add(NoApplicationTable(table.Key));
                continue;
            }

            var columns = ReadNames(connection, null, string.Format(SqlConstants.Schema.SelectColumns, table.Key), 1);
            var missing = table.Value.Where(c => !columns.Contains(c)).ToList();

            if (missing.Count > 0)
                problems.Add($"The table {table.Key} has no column {string.Join(", ", missing)}.");
        }

        return problems;
    }

    private static string NewerVersion(int version) =>
        $"The database was made by a newer version of the application (schema version {version}, this one knows up to {LatestVersion}).";

    private static string NoApplicationTable(string table) =>
        $"The database has other tables but no table {table}, which is created only in an empty database.";

    private static int ReadVersion(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = SqlConstants.Schema.SelectVersion;

        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static HashSet<string> ReadNames(SqliteConnection connection, SqliteTransaction? transaction, string sql, int column)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        using var reader = command.ExecuteReader();

        while (reader.Read())
            names.Add(reader.GetString(column));

        return names;
    }
}
