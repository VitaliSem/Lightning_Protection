using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using Microsoft.Data.Sqlite;

namespace LP.Data;

public class SqliteDatabaseFileConnection : IDatabaseConnection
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

        try
        {
            List<string> problems;

            using (var connection = SqliteDatabase.CreateConnection(path, createIfMissing: isDefault))
            {
                connection.Open();

                try
                {
                    problems = SqliteSchema.FindProblems(connection);
                }
                finally
                {
                    connection.Close();
                    // A pooled connection would keep the checked file open and locked
                    SqliteConnection.ClearPool(connection);
                }
            }

            return problems.Count == 0
                ? OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Connected)
                : OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.IncompatibleSchema, string.Join(" ", problems));
        }
        catch (Exception ex)
        {
            return OperationResult<DatabaseConnectionState>.Ok(
                DatabaseConnectionState.Failed, $"The database cannot be opened: {ex.GetBaseException().Message}");
        }
    }
}
