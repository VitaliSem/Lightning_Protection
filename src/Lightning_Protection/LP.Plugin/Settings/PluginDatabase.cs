using LP.Core.Interfaces;
using LP.Data;
using LP.Data.Repositories;

namespace LP.Plugin.Settings;

/// <summary>
/// The plugin's database: the SQLite file chosen in the settings, or by default the one in the user's local application data,
/// apart from the settings and the bundle. A chosen file is never swapped for another one.
/// </summary>
public static class PluginDatabase
{
    public static IDatabaseConnection CreateConnection() => new SqliteDatabaseFileConnection();

    public static ILightningProtectorRecordRepositoryFactory CreateRecordRepositoryFactory() => new LightningProtectorRecordRepositoryFactory();
}
