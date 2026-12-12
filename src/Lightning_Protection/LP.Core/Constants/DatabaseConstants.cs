namespace LP.Core.Constants
{
    public static class DatabaseConstants
    {
        public static class FileNames
        {
            public const string Sqlite = "lightning-protection.sqlite";
        }

        public static class FileExtensions
        {
            public const string Sqlite = ".sqlite";
            public const string Db = ".db";

            public static readonly string[] All = { Sqlite, Db };
        }

        public static class Paths
        {
            // Per-user folder under %LocalAppData% (not roaming), apart from the settings and the installed bundle.
            public const string UserFolder = SettingsConstants.Paths.UserFolder + @"\Data";
        }

        // The names a DatabaseOptions selects its provider by.
        public static class Providers
        {
            public const string Sqlite = "Sqlite";
        }
    }
}
