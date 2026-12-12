# LP.Data

Project-specific guidance for `LP.Data`, the Entity Framework Core boundary of the application database. Cross-project rules are in the repository root `CLAUDE.md`. The storage policy and its alternatives are in `docs/database.md`.

## Targets and EF Core versions

- `netstandard2.0;net8.0`. The net48 LP.Plugin (AutoCAD 2024) uses the `netstandard2.0` build, the net8.0-windows LP.Plugin (AutoCAD 2025+) the `net8.0` one.
- Each target has its own EF Core: **3.1** for `netstandard2.0` (the last version that runs on .NET Framework, out of support) and **8** (LTS) for `net8.0`, both through `Microsoft.EntityFrameworkCore.Sqlite`. Keep both references on the same major version when updating.
- Write code against the API both versions share. When that is impossible, use `#if NET8_0_OR_GREATER`, and keep the 3.1 branch working.
- C# 12, nullable and implicit usings (as in LP.Plugin); the `netstandard2.0` build has no `[NotNullWhen]` and similar attributes, so return `OperationResult` instead of `Try…(out …)` patterns.
- References LP.Core only; never AutoCAD or LP.UI.

## Structure

- `Providers/IDatabaseProvider` — one database engine: its `Name` (the `DatabaseOptions.Provider` that selects it, matched ignoring case), `Prepare` (what the database needs before it is opened; never changes other files) and `Configure` (the EF provider on a `DbContextOptionsBuilder`).
- `Providers/Sqlite/SqliteDatabaseProvider` — the only SQLite-aware code. `CreateOptions(path)` gives the `DatabaseOptions` of a database file (opened read-write, created when missing; `CreateOptions(path, createIfMissing: false)` never creates it); `Prepare` creates the folder of the file (nothing for `:memory:`).
- `DatabaseProviderRegistry` — the providers by name; `CreateDefault()` registers SQLite; `Find` fails for an empty or unknown name.
- `DbContextOptionsFactory` — `Create<TContext>(DatabaseOptions)`: the `DbContextOptions<TContext>` of the selected provider, after its `Prepare`. Every context takes its options in its constructor; none configures a provider in `OnConfiguring`.
- `DatabaseConnectionCheck` — `Check(DatabaseOptions)`: opens and closes the database through an empty private context (a new SQLite file is created empty).
- `Providers/Sqlite/SqliteDatabaseFileConnection` — implements LP.Core `IDatabaseConnection` for the Database tab of the settings: `Check(path)` returns a `DatabaseConnectionState`. Only the default per-user database is created when missing; a chosen file that is missing is `FileNotFound` (nothing is created), one that cannot be opened or is not a SQLite database is `Failed` with the reason in the message. It compares the file with the `LightningProtectionDbContext` model, so new entities and columns are checked without changing it: an empty database is `Connected` (`EnsureCreated` makes its tables on first use); one with tables (counted as `EnsureCreated` counts them) but without a table of the model, or whose table lacks a mapped column, is `IncompatibleSchema` with the missing table or columns in the message. Extra tables and columns are allowed. It creates no tables and clears the connection from the pool (net8), so the checked file is not kept open. Never falls back to another file.
- `LightningProtectionDbContext` — the application context. `LightningProtectors` (`Entities/LightningProtectorEntity`) maps to the table `lightning_protectors` with the snake_case columns `id` (GUID, set by the code), `name` and `type` (required), `height` (metres, required), `description` (optional) and `created_at` (UTC, read back as `DateTimeKind.Utc` because SQLite keeps no kind). The column lengths come from LP.Core `LightningProtectorRecordService`.
- `Repositories/LightningProtectorRecordRepository` — implements LP.Core `ILightningProtectorRecordRepository`: `Create` (new id, UTC creation time), `Update` (keeps id and creation time), `Delete`, `GetAll` (sorted by the database: creation order, then name in the provider's default collation, case-sensitive in SQLite) and `Count`. `LightningProtectorRecordService.Validate` checks the values before the database is touched; an unknown id fails. Names may repeat; records are told apart by their id. Each operation opens its own context and calls `EnsureCreated` first.
- `Repositories/LightningProtectorRecordRepositoryFactory` — implements LP.Core `ILightningProtectorRecordRepositoryFactory`: `Open(path)` gives the repository of a SQLite file, with the rules of `SqliteDatabaseFileConnection` (an invalid path fails; only the default per-user database is created when missing, a missing chosen file fails). Used by the records dialog of the Database settings tab, which works on the file shown there.
- LP.Core holds what is not EF: `DatabaseOptions`, `LightningProtectorRecord` / `LightningProtectorRecordDto` (`Models/Database/`), `ILightningProtectorRecordRepository`, `LightningProtectorRecordService` (validation), `DatabaseConstants` (file name, folder, extensions, provider names), `DatabasePathHelper` (`GetUserDatabasePath`, `Resolve`, `IsUserDatabasePath`, `Validate`), `IDatabaseConnection` and `DatabaseConnectionState`.

All methods return `OperationResult` and never throw across the project boundary.

## Adding a provider (e.g. PostgreSQL)

1. A provider name in LP.Core `DatabaseConstants.Providers`.
2. `Providers/<Name>/<Name>DatabaseProvider` implementing `IDatabaseProvider` (`UseNpgsql` etc. in `Configure`).
3. One `Register` line in `DatabaseProviderRegistry.CreateDefault`.
4. A conditional package reference per target (e.g. `Npgsql.EntityFrameworkCore.PostgreSQL` 3.1 / 8).

Nothing else in the common code changes.

## Scope so far

One entity, the lightning protector records, with its persistence methods; the only reader and writer is the records dialog of the Database settings tab (LP.UI), and no AutoCAD command uses them yet. `LP.Plugin/Settings/PluginDatabase` gives the options of the database file of the settings (`CreateOptions(settings)`, created only for the default file), the factory, the `SqliteDatabaseFileConnection` the settings window checks the file with and the `LightningProtectorRecordRepositoryFactory` of its records dialog; LP.UI.App references LP.Data for the same two.

A chosen SQLite file that already has other tables but no `lightning_protectors` gets no table from `EnsureCreated` (see below); the connection check reports it as `IncompatibleSchema`, so the Database tab shows why and keeps the records dialog closed.

The schema comes from `EnsureCreated`, which creates the tables only in a database that has none. The next entity therefore needs migrations (or another schema strategy) that work with both EF Core versions, otherwise existing database files will lack its table.

## Running inside AutoCAD

- **net48**: AutoCAD 2024 runs the plugin with `acad.exe.config`, so the binding redirects EF Core 3.1's dependencies need never apply (e.g. `Microsoft.Bcl.AsyncInterfaces` asks for `System.Threading.Tasks.Extensions` 4.2.0.0 while 4.2.0.1 is shipped, which failed with "Could not load file or assembly"). LP.Plugin `Hosting/PluginAssemblyResolver`, registered by `PluginApplication.Initialize` when AutoCAD loads the plugin, answers `AppDomain.AssemblyResolve` with an assembly of the same name and key and an equal or higher version, already loaded or from the plugin folder. Checked outside AutoCAD by a .NET Framework host that loads `LP.Data` with `LoadFrom` and no redirects (fails without the resolver, opens, creates and counts with it); not yet in AutoCAD 2024 itself, where other plugins may have loaded other versions of `Newtonsoft.Json` or `System.*` packages first.
- **Native SQLite**: `e_sqlite3.dll` is shipped in `runtimes\win-x64\native\` next to the plugin assemblies of both targets; the same host found it there from a `LoadFrom` load. If AutoCAD's load context does not, copy it next to `LP.Plugin.dll` as well.

## Tests

`LP.Data.Tests` (`net8.0`, so EF Core 8 only; the 3.1 build is checked by building LP.Plugin for `net48`). Database files go in a `TempFolder` per test class, which clears the SQLite connection pools before deleting the folder.
