using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Data.Providers.Sqlite;

namespace LP.Data.Repositories;

/// <summary>The lightning protector records of a SQLite database file.</summary>
public class LightningProtectorRecordRepositoryFactory(DbContextOptionsFactory optionsFactory) : ILightningProtectorRecordRepositoryFactory
{
    /// <summary>
    /// Gives the records of the file; only the default per-user database is created when missing,
    /// a chosen file that is missing fails instead of being created.
    /// </summary>
    public OperationResult<ILightningProtectorRecordRepository> Open(string path)
    {
        var valid = DatabasePathHelper.Validate(path);

        if (!valid.IsSuccess)
            return OperationResult<ILightningProtectorRecordRepository>.Fail(valid.Message);

        var isDefault = DatabasePathHelper.IsUserDatabasePath(path);

        if (!isDefault && !File.Exists(path))
            return OperationResult<ILightningProtectorRecordRepository>.Fail($"The database file {path} was not found.");

        var options = SqliteDatabaseProvider.CreateOptions(path, createIfMissing: isDefault);

        return OperationResult<ILightningProtectorRecordRepository>.Ok(new LightningProtectorRecordRepository(optionsFactory, options));
    }
}
