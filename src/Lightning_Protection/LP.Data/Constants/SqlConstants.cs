using LP.Core.Constants;

namespace LP.Data.Constants;

// The SQLite queries and commands of the application; values are passed as @ parameters, never pasted into the text.
public static class SqlConstants
{
    // The schema migration scripts, one per version, run in order by SqliteSchema. A shipped script never changes,
    // so they spell their names out rather than taking them from DatabaseConstants; a schema change is a new script.
    public static class Migrations
    {
        // Creates the table only when missing, so an unversioned file (user_version 0) that already has it keeps its rows
        public const string V1CreateLightningProtectors =
            """
            CREATE TABLE IF NOT EXISTS "lightning_protectors" (
                "id" TEXT NOT NULL CONSTRAINT "PK_lightning_protectors" PRIMARY KEY,
                "name" TEXT NOT NULL,
                "type" TEXT NOT NULL,
                "height" REAL NOT NULL,
                "description" TEXT NULL,
                "created_at" TEXT NOT NULL
            );
            """;
    }

    public static class LightningProtectors
    {
        private const string Table = DatabaseConstants.Tables.LightningProtectors;
        private const string Id = DatabaseConstants.Columns.LightningProtectors.Id;
        private const string Name = DatabaseConstants.Columns.LightningProtectors.Name;
        private const string Type = DatabaseConstants.Columns.LightningProtectors.Type;
        private const string Height = DatabaseConstants.Columns.LightningProtectors.Height;
        private const string Description = DatabaseConstants.Columns.LightningProtectors.Description;
        private const string CreatedAt = DatabaseConstants.Columns.LightningProtectors.CreatedAt;

        // The repository reads the selected columns by position, in this order
        private const string Select = $"SELECT {Id}, {Name}, {Type}, {Height}, {Description}, {CreatedAt} FROM {Table}";

        public const string SelectAll = $"{Select} ORDER BY {CreatedAt}, {Name};";
        public const string SelectById = $"{Select} WHERE {Id} = @id;";
        public const string Count = $"SELECT COUNT(*) FROM {Table};";

        public const string Insert =
            $"INSERT INTO {Table} ({Id}, {Name}, {Type}, {Height}, {Description}, {CreatedAt}) " +
            "VALUES (@id, @name, @type, @height, @description, @created_at);";

        public const string Update =
            $"UPDATE {Table} SET {Name} = @name, {Type} = @type, {Height} = @height, {Description} = @description WHERE {Id} = @id;";

        public const string Delete = $"DELETE FROM {Table} WHERE {Id} = @id;";
    }

    public static class Schema
    {
        public const string SelectVersion = "PRAGMA user_version;";

        // PRAGMA takes no parameters: {0} is the schema version, formatted in by the code
        public const string SetVersion = "PRAGMA user_version = {0};";

        public const string SelectTables =
            "SELECT name FROM sqlite_master WHERE type = 'table' AND rootpage IS NOT NULL AND name <> 'sqlite_sequence';";

        // PRAGMA takes no parameters: {0} is a table name of the schema, never user input; the columns' names are in column 1
        public const string SelectColumns = "PRAGMA table_info(\"{0}\");";
    }
}
