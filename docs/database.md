# Application database

Lightning Protection is gaining a database for its application data, through Entity Framework Core. This document records where the database lives, why, and how other database engines can be added. The code rules are in `src/Lightning_Protection/LP.Data/AGENTS.md`.

So far the database can be configured and opened and holds one table, `lightning_protectors` (the lightning protector records: `id` GUID, `name`, `type`, `height` in metres, `description`, `created_at` in UTC), with create, edit, delete, get-all and count but no business logic on top yet; the plugin does not open it yet. The table is created by EF Core's `EnsureCreated` the first time records are read or written; there are no migrations yet.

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

## Alternatives considered

| Option | Why not (for now) |
|--------|-------------------|
| `%APPDATA%` next to `settings.json` (roaming) | A roaming profile copies files at sign-in and sign-out. A SQLite file that is open or locked then may be copied half-written or conflict between machines. Small settings files suit roaming; a live database does not. |
| A configurable path or connection string | Useful for advanced deployments and possible later: `DatabaseOptions` already carries a provider and a connection string, so a setting can supply them without code changes. But a SQLite file on a network share is not a multi-user database: SQLite's file locking over SMB is unreliable and can corrupt the file. |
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
