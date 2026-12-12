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

        // The table names of the current schema; a migration script keeps its own literal names, since it never changes once shipped.
        public static class Tables
        {
            public const string LightningProtectors = "lightning_protectors";
        }

        // The column names of the current schema, per table; All lists every column of the table.
        public static class Columns
        {
            public static class LightningProtectors
            {
                public const string Id = "id";
                public const string Name = "name";
                public const string Type = "type";
                public const string Height = "height";
                public const string Description = "description";
                public const string CreatedAt = "created_at";

                public static readonly string[] All = { Id, Name, Type, Height, Description, CreatedAt };
            }
        }
    }
}
