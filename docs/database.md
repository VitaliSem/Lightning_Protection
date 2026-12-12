# Application database

Lightning Protection is gaining a database for its application data, through Entity Framework Core. This document records where the database lives, why, and how other database engines can be added. The code rules are in `src/Lightning_Protection/LP.Data/AGENTS.md`.

So far the database can be configured and opened and holds one table, `lightning_protectors` (the lightning protector records: `id` GUID, `name`, `type`, `height` in metres, `description`, `created_at` in UTC), with create, edit, delete, get-all and count (names may repeat); the records are managed in the records dialog of the Database settings tab (on the file shown there), and no AutoCAD command uses them yet. The table is created by EF Core's `EnsureCreated` the first time records are read or written; there are no migrations yet.

## Location

```text
%LOCALAPPDATA%\Autodesk\ApplicationPlugins\LightningProtection\Data\lightning-protection.sqlite
```

- **Per user**: every Windows user has their own database, which they can write without administrator rights.
- **Local, not roaming**: `%LOCALAPPDATA%` stays on the machine. A live SQLite file must not be synchronized between machines by a roaming profile.
- **Apart from the settings**: the small per-user settings stay in `%APPDATA%\Autodesk\ApplicationPlugins\LightningProtection\settings.json`. The database folder is a different one, and opening the database never touches the settings file.
- **Apart from the installed bundle**: `%ProgramData%\Autodesk\ApplicationPlugins\LightningProtection.bundle` is machine-wide, read-only for users and replaced on every upgrade. The MSI never creates, changes or removes the database folder, so the data survives upgrades and uninstalls.
- The folder is not named `*.bundle`, which AutoCAD would scan as a plugin.

The folder is created the first time the database is opened, and the file then, empty.

## Choosing another database file

The **Database** tab of the Settings page shows the database file and whether it connects, and **Browse…** chooses another SQLite file (`.sqlite` or `.db`).

- **Where the choice is kept**: on Apply, in the user's `settings.json` as `"database": { "path": "D:\\Projects\\LP\\rods_catalog.sqlite" }`. Without that value the default per-user database above is used, so the settings file never stores a machine-specific default. The installer's `defaults.json` has no value.
- **Only the default database is created**: a chosen file must exist (the file dialog only offers existing files) and is opened without the create flag. When it later goes missing, the tab reports "file not found".
- **No silent fallback**: a chosen file that is missing or cannot be opened stays selected and is shown as an error. It is never replaced by the default or by any other database (`SqliteDatabaseFileConnection` in LP.Data, through the LP.Core `IDatabaseConnection`; `PluginDatabase.CreateOptions(settings)` in the plugin).
- **The check**: it opens the file and compares its tables with the application schema, so a file that is not a SQLite database is reported as an error. An empty database connects, because its tables are created when it is first used. A database with other tables that lacks an application table, or whose application table lacks a column, is reported as not fitting the application, since the tables are created only in an empty database. It creates no tables, and it does not keep the file open.
- **A newly chosen file that does not connect (or does not fit) cannot be applied**; a saved one that stopped connecting does not block the other tabs.
- A SQLite file on a network share is still not a multi-user database: SQLite's file locking over SMB is unreliable and can corrupt the file. A shared catalog belongs in a server database (below).

## Alternatives considered

| Option | Why not (for now) |
|--------|-------------------|
| `%APPDATA%` next to `settings.json` (roaming) | A roaming profile copies files at sign-in and sign-out. A SQLite file that is open or locked then may be copied half-written or conflict between machines. Small settings files suit roaming; a live database does not. |
| A configurable connection string | The SQLite file path is configurable (above); a full connection string or another provider is not yet. `DatabaseOptions` already carries a provider and a connection string, so a setting can supply them without code changes. |
| A server database (PostgreSQL) | The right choice for data shared between users. It needs a server and its administration, so it is a later, separate task. The infrastructure is ready for it (below). |

## Entity Framework Core and the AutoCAD versions

The plugin runs on .NET Framework 4.8 in AutoCAD 2024 and on .NET 8 in AutoCAD 2025+. EF Core 8 does not run on .NET Framework, so each target uses its own EF Core:

| AutoCAD | Plugin target | LP.Data build | EF Core |
|---------|---------------|---------------|---------|
| 2024 | `net48` | `netstandard2.0` | 3.1 (last version for .NET Framework, out of support) |
| 2025–2026 | `net8.0-windows` | `net8.0` | 8 (LTS) |

The common code uses only what both versions offer.

## Adding a database engine

The engines are providers selected by name (`DatabaseOptions.Provider`). The common part (`DatabaseProviderRegistry`, `DbContextOptionsFactory`, every future context) knows nothing about SQLite. Adding PostgreSQL means a provider class, one registration line and the provider's package for each target. The steps are in `LP.Data/AGENTS.md`.
