using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Database;
using LP.Core.Models.Settings;
using LP.Data;
using LP.Data.Providers.Sqlite;
using LP.Data.Repositories;

namespace LP.Plugin.Settings;

/// <summary>
/// The plugin's database: the SQLite file chosen in the settings, or by default the one in the user's local application data,
/// apart from the settings and the bundle. A chosen file is never swapped for another one.
/// </summary>
public static class PluginDatabase
{
    public static DatabaseOptions CreateOptions(ApplicationSettings settings)
    {
        var path = DatabasePathHelper.Resolve(settings);

        return SqliteDatabaseProvider.CreateOptions(path, createIfMissing: DatabasePathHelper.IsUserDatabasePath(path));
    }

    public static DbContextOptionsFactory CreateOptionsFactory() => new(DatabaseProviderRegistry.CreateDefault());

    public static IDatabaseConnection CreateConnection() => new SqliteDatabaseFileConnection(CreateOptionsFactory());

    public static ILightningProtectorRecordRepositoryFactory CreateRecordRepositoryFactory() =>
        new LightningProtectorRecordRepositoryFactory(CreateOptionsFactory());
}
