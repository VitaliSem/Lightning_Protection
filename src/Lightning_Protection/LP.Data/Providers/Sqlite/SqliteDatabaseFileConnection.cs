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
    /// Opens the SQLite file and reads its schema version, so a file that is not a SQLite database fails.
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

        var created = optionsFactory.Create<ProbeContext>(SqliteDatabaseProvider.CreateOptions(path, createIfMissing: isDefault));

        if (!created.IsSuccess)
            return OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Failed, created.Message);

        try
        {
            using (var context = new ProbeContext(created.Result))
            {
                context.Database.OpenConnection();

                try
                {
                    using (var command = context.Database.GetDbConnection().CreateCommand())
                    {
                        command.CommandText = "PRAGMA schema_version;";
                        command.ExecuteScalar();
                    }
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

            return OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Connected);
        }
        catch (Exception ex)
        {
            return OperationResult<DatabaseConnectionState>.Ok(
                DatabaseConnectionState.Failed, $"The database cannot be opened: {ex.Message}");
        }
    }

    private sealed class ProbeContext(DbContextOptions<ProbeContext> options) : DbContext(options);
}
