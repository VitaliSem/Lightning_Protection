using System.Data.Common;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LP.Data.Providers.Sqlite;

public class SqliteDatabaseFileConnection(DbContextOptionsFactory optionsFactory) : IDatabaseConnection
{
    /// <summary>
    /// Opens the SQLite file and compares its tables with the application schema, so a file that is not a SQLite
    /// database fails and one whose tables the application cannot use or create is reported as incompatible.
    /// Only the default per-user database is created when missing; a chosen file that is missing is reported as such.
    /// </summary>
    public OperationResult<DatabaseConnectionState> Check(string path)
    {
        var valid = DatabasePathHelper.Validate(path);

        if (!valid.IsSuccess)
            return OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Failed, valid.Message);

        var isDefault = DatabasePathHelper.IsUserDatabasePath(path);

        if (!isDefault && !File.Exists(path))
            return OperationResult<DatabaseConnectionState>.Ok(
                DatabaseConnectionState.FileNotFound, $"The database file {path} was not found.");

        var created = optionsFactory.Create<LightningProtectionDbContext>(SqliteDatabaseProvider.CreateOptions(path, createIfMissing: isDefault));

        if (!created.IsSuccess)
            return OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Failed, created.Message);

        try
        {
            var problems = new List<string>();

            using (var context = new LightningProtectionDbContext(created.Result))
            {
                context.Database.OpenConnection();

                try
                {
                    problems.AddRange(FindSchemaProblems(context));
                }
                finally
                {
                    context.Database.CloseConnection();
#if NET8_0_OR_GREATER
                    // A pooled connection would keep the checked file open and locked
                    SqliteConnection.ClearPool((SqliteConnection)context.Database.GetDbConnection());
#endif
                }
            }

            return problems.Count == 0
                ? OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Connected)
                : OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.IncompatibleSchema, string.Join(" ", problems));
        }
        catch (Exception ex)
        {
            return OperationResult<DatabaseConnectionState>.Ok(
                DatabaseConnectionState.Failed, $"The database cannot be opened: {ex.Message}");
        }
    }

    private static IEnumerable<string> FindSchemaProblems(LightningProtectionDbContext context)
    {
        var connection = context.Database.GetDbConnection();

        var tables = ReadNames(connection,
            "SELECT name FROM sqlite_master WHERE type = 'table' AND rootpage IS NOT NULL;", 0);

        if (tables.Count == 0)
            yield break;

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            var table = entityType.GetTableName();

            if (table is null)
                continue;

            if (!tables.Contains(table))
            {
                yield return $"The database has other tables but no table {table}, which is created only in an empty database.";
                continue;
            }

            var columns = ReadNames(connection, $"PRAGMA table_info(\"{table.Replace("\"", "\"\"")}\");", 1);
            var missing = entityType.GetProperties()
                .Select(p => p.GetColumnName())
                .Where(c => !columns.Contains(c))
                .ToList();

            if (missing.Count > 0)
                yield return $"The table {table} has no column {string.Join(", ", missing)}.";
        }
    }

    private static HashSet<string> ReadNames(DbConnection connection, string sql, int column)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using (var command = connection.CreateCommand())
        {
            command.CommandText = sql;

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                    names.Add(reader.GetString(column));
            }
        }

        return names;
    }
}
