using LP.Core.Models.Settings;
using LP.Core.Services;

namespace LP.Plugin.Settings;

/// <summary>The application settings as the plugin reads them: the bundle's defaults overlaid with the user's settings.</summary>
public static class PluginSettings
{
    public static JsonSettingsStore CreateStore()
    {
        var assemblyFolder = System.IO.Path.GetDirectoryName(typeof(PluginSettings).Assembly.Location) ?? "";

        return new JsonSettingsStore(JsonSettingsStore.GetDefaultsPath(assemblyFolder), JsonSettingsStore.GetUserSettingsPath());
    }

    /// <summary>
    /// Reads the settings anew, so a change applied in the UI window is used by the next command;
    /// falls back to the built-in defaults when they cannot be read.
    /// </summary>
    public static ApplicationSettings Load()
    {
        var loaded = CreateStore().Load();

        return loaded.IsSuccess && loaded.Result is not null ? loaded.Result : ApplicationSettings.CreateDefault();
    }
}
