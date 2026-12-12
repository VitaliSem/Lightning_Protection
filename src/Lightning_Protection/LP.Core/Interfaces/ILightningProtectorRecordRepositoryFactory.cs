using LP.Core.Models.Base;

namespace LP.Core.Interfaces
{
    /// <summary>Opens the lightning protector records of a database file.</summary>
    public interface ILightningProtectorRecordRepositoryFactory
    {
        /// <summary>
        /// Gives the records of the database file; only the default per-user database is created when missing,
        /// any other file is never created or replaced.
        /// </summary>
        OperationResult<ILightningProtectorRecordRepository> Open(string path);
    }
}
