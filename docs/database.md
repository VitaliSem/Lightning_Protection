# Application database

Lightning Protection is gaining a database for its application data, through ADO.NET (`Microsoft.Data.Sqlite`) with hand-written SQL and its own schema migrations. This document records where the database lives, why, and how other database engines can be added. The code rules are in `src/Lightning_Protection/LP.Data/AGENTS.md`.

So far the database can be configured and opened and holds one table, `lightning_protectors` (the lightning protector records: `id` GUID, `name`, `type`, `height` in metres, `description`, `created_at` in UTC), with create, edit, delete, get-all and count (names may repeat); the records are managed in the records dialog of the Database settings tab (on the file shown there), and no AutoCAD command uses them yet. The schema is created and brought up to date by the application's migrations (numbered by the file's `PRAGMA user_version`) the first time records are read or written (see below).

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
- **No silent fallback**: a chosen file that is missing or cannot be opened stays selected and is shown as an error. It is never replaced by the default or by any other database (`SqliteDatabaseFileConnection` in LP.Data, through the LP.Core `IDatabaseConnection`).
- **The check**: it opens the file and compares its tables with the application schema, so a file that is not a SQLite database is reported as an error. An empty database connects, because its tables are created when it is first used. A database with other tables that lacks an application table, or whose application table lacks a column, is reported as not fitting the application, since the tables are created only in an empty database; so is a database made by a newer version of the application. It creates no tables, and it does not keep the file open.
- **A newly chosen file that does not connect (or does not fit) cannot be applied**; a saved one that stopped connecting does not block the other tabs.
- A SQLite file on a network share is still not a multi-user database: SQLite's file locking over SMB is unreliable and can corrupt the file. A shared catalog belongs in a server database (below).

## Alternatives considered

| Option | Why not (for now) |
|--------|-------------------|
| `%APPDATA%` next to `settings.json` (roaming) | A roaming profile copies files at sign-in and sign-out. A SQLite file that is open or locked then may be copied half-written or conflict between machines. Small settings files suit roaming; a live database does not. |
| A server database (PostgreSQL) or several engines | The right choice for data shared between users. It needs a server and its administration, so it would be a separate task. SQLite is the only engine planned (see below). |

## Data access and the AutoCAD versions

The plugin runs on .NET Framework 4.8 in AutoCAD 2024 and on .NET 8 in AutoCAD 2025+. Both use the same `Microsoft.Data.Sqlite` 8 (its `netstandard2.0` build runs on .NET Framework):

| AutoCAD | Plugin target | LP.Data build | Shipped data assemblies |
|---------|---------------|---------------|-------------------------|
| 2024 | `net48` | `netstandard2.0` | `Microsoft.Data.Sqlite`, 3 `SQLitePCLRaw.*`, 4 `System.*` polyfills, native `e_sqlite3` |
| 2025–2026 | `net8.0-windows` | `net8.0` | `Microsoft.Data.Sqlite`, 3 `SQLitePCLRaw.*`, native `e_sqlite3` |

The data layer is hand-written SQL over ADO.NET with its own migrations (below), without an ORM, which keeps the shipped assemblies to the few above.

## Schema migrations

The schema version of a database file is its `PRAGMA user_version`. LP.Data keeps an ordered list of migration scripts; when a file is opened for its records, the scripts it has not had yet run in one transaction and the version is set. An unversioned file (version 0) that already has the `lightning_protectors` table keeps its rows and is only marked as version 1. A file without the application's tables but with other tables is never changed, and a file made by a newer release is refused rather than downgraded. How to add a migration is in `LP.Data/AGENTS.md`.

## One database engine

SQLite is the only engine. LP.Data opens files directly through `SqliteDatabase`, and its SQL and migrations are SQLite's. If a server database is ever needed, it would be a new data layer behind the same LP.Core interfaces (`ILightningProtectorRecordRepository`, `IDatabaseConnection`), with its own SQL and migrations.
