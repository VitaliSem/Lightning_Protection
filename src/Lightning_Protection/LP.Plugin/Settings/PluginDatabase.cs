using LP.Core.Helpers;
using LP.Core.Models.Database;
using LP.Data;
using LP.Data.Providers.Sqlite;

namespace LP.Plugin.Settings;

/// <summary>The plugin's database: SQLite in the user's local application data, apart from the settings and the bundle.</summary>
public static class PluginDatabase
{
    public static DatabaseOptions CreateOptions() =>
        SqliteDatabaseProvider.CreateOptions(DatabasePathHelper.GetUserDatabasePath());

    public static DbContextOptionsFactory CreateOptionsFactory() =>
        new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault());
}
