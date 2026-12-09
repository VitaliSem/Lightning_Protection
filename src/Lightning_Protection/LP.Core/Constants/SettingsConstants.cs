namespace LP.Core.Constants
{
    public static class SettingsConstants
    {
        public const int SchemaVersion = 1;

        public static class FileNames
        {
            public const string Defaults = "defaults.json";
            public const string UserSettings = "settings.json";
        }

        public static class Paths
        {
            // Per-user folder under %AppData%; never named *.bundle, which AutoCAD would scan as a plugin.
            public const string UserFolder = @"Autodesk\ApplicationPlugins\LightningProtection";

            // The defaults file relative to the plugin assembly folder (Contents\net48 or Contents\net8 of the bundle).
            public const string DefaultsRelativeToAssembly = @"..\Resources\" + FileNames.Defaults;
        }
    }
}
