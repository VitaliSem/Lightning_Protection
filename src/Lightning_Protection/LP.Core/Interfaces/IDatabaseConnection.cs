using LP.Core.Enums;
using LP.Core.Models.Base;

namespace LP.Core.Interfaces
{
    /// <summary>The connection to the application database file.</summary>
    public interface IDatabaseConnection
    {
        /// <summary>
        /// Opens the SQLite database file and reports whether it connects; the message carries the reason of a failure.
        /// Only the default per-user database is created when missing; any other file is never created or replaced.
        /// </summary>
        OperationResult<DatabaseConnectionState> Check(string path);
    }
}
