# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Test Commands

All commands should be run from the `src/Lightning_Protection/` directory where the solution file lives.

```bash
cd src/Lightning_Protection

# Build the entire solution (LP.Plugin and LP.UI build for net48 and net8.0-windows,
# so the full build needs Windows)
dotnet build Lightning_Protection.slnx

# Launch the WPF main window (standalone, not connected to AutoCAD)
dotnet run --project LP.UI.App/LP.UI.App.csproj

# Build only the core library (works cross-platform, no AutoCAD packages needed)
dotnet build LP.Core/LP.Core.csproj

# Build the AutoCAD plugin for one target only
dotnet build LP.Plugin/LP.Plugin.csproj -f net48             # AutoCAD 2024
dotnet build LP.Plugin/LP.Plugin.csproj -f net8.0-windows    # AutoCAD 2025+

# Run all tests
dotnet test LP.Core.Tests/LP.Core.Tests.csproj
dotnet test LP.UI.Tests/LP.UI.Tests.csproj
dotnet test LP.Data.Tests/LP.Data.Tests.csproj

# Run tests with verbose output
dotnet test LP.Core.Tests/LP.Core.Tests.csproj -v n

# Run a specific test class
dotnet test LP.Core.Tests/LP.Core.Tests.csproj --filter "FullyQualifiedName~SingleRodProtectionServiceTests"
dotnet test LP.Core.Tests/LP.Core.Tests.csproj --filter "FullyQualifiedName~DoubleRodProtectionServiceTests"

# Run a single test by name
dotnet test LP.Core.Tests/LP.Core.Tests.csproj --filter "FullyQualifiedName=LP.Core.Tests.Services.SN_4_04_03.SingleRodProtectionServiceTests.Calculate_P0900_H50_HxGround_ReturnsExpectedRadius"

# Run tests containing a keyword (e.g., a reliability level)
dotnet test LP.Core.Tests/LP.Core.Tests.csproj --filter "FullyQualifiedName~HxGround"

# Run with code coverage
dotnet test LP.Core.Tests/LP.Core.Tests.csproj --collect:"XPlat Code Coverage"

# Restore NuGet packages
dotnet restore Lightning_Protection.slnx

# Build from repo root with full paths
dotnet build src/Lightning_Protection/Lightning_Protection.slnx

# Build the release MSI installer (Windows; builds LP.Plugin in Release for both targets first)
dotnet build LightningProtection.Installer/LightningProtection.Installer.wixproj -c Release
# → LightningProtection.Installer/bin/x64/Release/LightningProtection.msi (steps in docs/release-build.md)
```

## Project Architecture

AutoCAD extension for calculating and visualizing lightning protection areas according to standard SN 4.04.03.

### Solution Projects (`src/Lightning_Protection/`)

- **LP.Core** (`netstandard2.0`) — Core domain logic with zero external dependencies. Contains models, calculation services, and abstraction interfaces for AutoCAD integration. Never references AutoCAD.
- **LP.Core.Tests** (`net8.0`, xUnit, `Xunit` as a global using) — Unit tests for LP.Core calculation services.
- **LP.Data** (multi-target `netstandard2.0;net8.0`) — the boundary of the application database, ADO.NET through `Microsoft.Data.Sqlite` with hand-written SQL (no ORM), SQLite only: `SqliteDatabase` (connection string, open with migrated schema), connection check, schema migrations on `PRAGMA user_version` (`SqliteSchema`); references LP.Core only. One table so far: the lightning protector records (`LightningProtectorRecordRepository`).
- **LP.Data.Tests** (`net8.0`, xUnit, `Xunit` as a global using) — Unit tests for LP.Data against temporary SQLite files.
- **LP.Plugin** (SDK-style with `UseWPF`, multi-target `net8.0-windows;net48`) — the single AutoCAD plugin project: `net48` for AutoCAD 2024, `net8.0-windows` for AutoCAD 2025+; references LP.Core, LP.Data and LP.UI (packages and compatibility rules in `LP.Plugin/AGENTS.md`).
- **LP.UI** (SDK-style WPF library, multi-target `net8.0-windows;net48`) — the main window with its sidebar and the Lightning protectors page; references LP.Core only. Opened in AutoCAD by the `lightning_protection_ui` command of LP.Plugin.
- **LP.UI.App** (`net8.0-windows`, WPF `WinExe`) — standalone launcher that runs the LP.UI window without AutoCAD, with sample protectors; references LP.Core, LP.Data (the database file check of the settings) and LP.UI.
- **LP.UI.Tests** (`net8.0-windows`, xUnit, `Xunit` as a global using) — Unit tests for the LP.UI view models.
- **LightningProtection.Installer** (WiX v5 SDK `.wixproj`, not in the `.slnx`) — the release MSI: builds LP.Plugin for both targets and installs the Autodesk bundle `LightningProtection.bundle` under `%ProgramData%\Autodesk\ApplicationPlugins\`.

`Directory.Build.props` (next to the `.slnx`) sets the shared `Version`, `Product` and `Company` for every project and the MSI.

The `packages/AutoCAD.NET.*.24.0.0/` folder is a gitignored leftover of the former `packages.config` setup; LP.Plugin restores AutoCAD packages from NuGet via `PackageReference`.

### Project-specific guidance

Each project keeps its own knowledge in an `AGENTS.md` next to its csproj. **Read the relevant file before working in that project:**

- [`src/Lightning_Protection/LP.Core/AGENTS.md`](src/Lightning_Protection/LP.Core/AGENTS.md) — C# 7.3 / netstandard2.0 rules, domain models, `ProtectionArea` convention, SN 4.04.03 calculation pipeline, services, `Constants/` and `Helpers/`, interfaces.
- [`src/Lightning_Protection/LP.Plugin/AGENTS.md`](src/Lightning_Protection/LP.Plugin/AGENTS.md) — net48/net8.0-windows compatibility rules, folder layout, DTO rule, lightning protector commands, `LightningProtectorFinder`, the UI command and its repository, `autocad-api` skill.
- [`src/Lightning_Protection/LP.Data/AGENTS.md`](src/Lightning_Protection/LP.Data/AGENTS.md) — the single SQLite package, `SqliteDatabase`, schema migrations and how to add one, the open AutoCAD runtime checks; storage policy in `docs/database.md`.
- [`src/Lightning_Protection/LP.UI/AGENTS.md`](src/Lightning_Protection/LP.UI/AGENTS.md) — WPF targets, hosting (AutoCAD command and `LP.UI.App`), design reference, folder layout (MVVM), Lightning protectors page.
- [`src/Lightning_Protection/LightningProtection.Installer/AGENTS.md`](src/Lightning_Protection/LightningProtection.Installer/AGENTS.md) — the WiX project, bundle staging, `PackageContents.xml`, versioning and GUID rules.

### AutoCAD bridge

LP.Core never references AutoCAD. LP.Plugin references LP.Core, calls its calculation services (through `LightningProtectionServiceFactory` and `ILightningProtectionService`) and converts their `ProtectionArea` results into AutoCAD entities.

### Conventions

- LP.Core is C# 7.3 without nullable or implicit usings; LP.Core.Tests, LP.UI.Tests, LP.Plugin and LP.UI use implicit usings and nullable (details in each project's `AGENTS.md`).
- Callers check `OperationResult.IsSuccess` and propagate `Message` / `Exception`; don't throw across project boundaries.
- Local variables are declared with `var` (built-in and BCL types, LP types, `OperationResult<T>`, collections, `out var`). Only AutoCAD API types (`Autodesk.AutoCAD.*`, e.g. `Database`, `Transaction`, `Editor`, `Entity`, `Point3d`, `ObjectId`) keep an explicit type, so the AutoCAD objects stand out. An explicit type is also fine where `var` cannot be used (no initializer, a `null` initializer, a declaration before a `using` block assigns it).
- `/// <summary>` comments on methods:
  - add one only when the method has complex logic. Leave out summaries on simple or self-explanatory methods (getters, thin wrappers, one-line lookups);
  - keep it to an abstract description of what the method does. Leave out implementation details such as property or parameter names, concrete values and constants, or step-by-step behaviour.
- No `/// <summary>` comments on properties or on data types (DTOs and models, such as those in `LP.Plugin/Models/`).

### Versioning

The project follows Semantic Versioning (`MAJOR.MINOR.PATCH`, currently in `0.y.z`). **At the end of every task, increase the version once** — a task is the whole user story of the branch, follow-up requests included, so if the branch already changed `Version` compared to `master`, don't bump it again (details in the skill) — according to the rules of the `semver` skill (`.claude/skills/semver/SKILL.md`), which defines what MAJOR, MINOR and PATCH mean for the plugin and its drawings. The version is changed only in `Version` of `src/Lightning_Protection/Directory.Build.props`. The assemblies, the MSI and the bundle's `PackageContents.xml` (filled at build time) take it from there. Name the old and new version in the task summary. Never move to `1.0.0` without the user's decision.

### Implementation Status

- Release MSI installer (`LightningProtection.Installer`) — **complete**: per-machine Autodesk bundle (`net48` for AutoCAD 2024, `net8` for 2025–2026, each with the `ru-RU` satellite of the UI texts), shared default settings in `Contents\Resources\defaults.json`; the per-user settings `%AppData%\Autodesk\ApplicationPlugins\LightningProtection\settings.json` are written by the plugin, never by the MSI (`docs/release-build.md`)

- Database infrastructure (`LP.Data`) — **complete** (infrastructure only): ADO.NET with `Microsoft.Data.Sqlite` for both targets, SQLite only, per-user database `%LOCALAPPDATA%\Autodesk\ApplicationPlugins\LightningProtection\Data\lightning-protection.sqlite` (`docs/database.md`); the `lightning_protectors` table (id GUID, name, type, height, description, created_at) with validated create, edit, delete, get-all and count through `LightningProtectorRecordRepository` (LP.Core `ILightningProtectorRecordRepository`, rules in `LightningProtectorRecordService`, names may repeat; opened per file by `LightningProtectorRecordRepositoryFactory`), schema from the LP.Data migrations on `PRAGMA user_version`; the database file can be another SQLite file chosen on the Database tab of the settings (kept as `database.path` in the user's settings, never created or silently replaced; only the default file is created), checked by `SqliteDatabaseFileConnection` (LP.Core `IDatabaseConnection`); the records are read and written by the records dialog of the Database settings tab, read by the From catalog dialog of the Lightning protectors page, created by the Add protector dialog when its **Save to database as a template** checkbox is checked and updated by the Edit protector dialog when its **Update the database record** checkbox is checked; a protector inserted from the catalog or saved as a template keeps its record's id in the invisible `DB_IDENTIFIER` block attribute (drawings whose block definition predates the tag are not upgraded, their protectors stay unlinked)

- Single rod protection area — **complete** (Table 10.1)
- Single wire protection area — **complete** (Table 10.2, including tangent-line geometry)
- Double rod protection area — **complete** (Tables 10.1 and 10.3; the horizontal section is built per 10.1.5: one outline below hc, one per rod at or above hc; beyond Lmax the protectors are refused as a double rod)
- Double wire protection area — **not implemented** (throws `NotImplementedException`)
- RD 34.21.122-87 calculations (`LP.Core/Services/RD_34_21_122/`) — **complete** (numbers only): single rod up to 600 m, single wire with the sag correction, double rod and multiple rod (every pair within Lmax, paired and outlined by the SN combined service, holes kept) for zones A and B, returning the SN result models; `CalculationMethod.RD_34_21_122` with the factory's `RD_34_21_122.LightningProtectionService` (the RD calculations drawn by the SN outline builders; double wire not implemented, as in SN), offered by the area commands and by its method page in the window (the reliabilities 0.995 and 0.950 of zones A and B, chosen as zone A or B)
- AutoCAD plugin (`LP.Plugin`) — **in progress**: `lightning_protector_insert`, `lightning_protector_edit`, `lightning_protector_toggle_active`, `lightning_protector_delete` and `lightning_protector_focus` implemented (delete also removes the protection areas the protector takes part in; edit asks whether to remove them, default No; the protector block is on layer `0` / ByLayer and its references go on the active or inactive protectors layer of the settings, moved by toggle and edit); `lightning_protection_area_single_rod` draws the single-rod protection area, `lightning_protection_area_single_wire` the single-wire protection area between two suspension points and `lightning_protection_area_double_rod` the double-rod protection area of two protectors and `lightning_protection_area_combined` one combined area of a listed set of protectors (the union of the double-rod areas of every pair within Lmax, holes kept) (method choice: SN 4.04.03, SO 153-34.21.122-2003, which reuses the SN calculation, or RD 34.21.122-87, which asks for the protection zone A or B and calculates, stores and labels its reliability, 0.995 or 0.950; areas linked to their protectors through extended data); the double wire drawing command not yet
- WPF UI (`LP.UI`) — **in progress**: main window with the Lightning protectors page, opened in AutoCAD by `lightning_protection_ui` or standalone by `LP.UI.App`; the status bar at the bottom of the window shows the drawing name, the database file of the saved settings with a green (connected) or red (disconnected) dot, and the drawing's scale, units and precision (no language, no area count), read again on window activation, after Apply of the settings and after a language change; the grid lists the drawing's protectors (attributes, X; Y, go-to-drawing button); **Add** and **Edit** open the protector dialog in add or edit mode (sharing the `lightning_protector_insert` / `lightning_protector_edit` logic; add can also save the new protector as a database record through the **Save to database as a template** checkbox (enabled while the database file of the settings connects and a type is chosen; the Title becomes the record name and is then required; UI only, the command never saves records); edit keeps the position, can switch the active status and, through an unchecked-by-default checkbox, remove the protector's protection areas, and, for a protector linked to a database record (its `DB_IDENTIFIER`, set by the catalog insert and the saved template), through the **Update the database record** checkbox (enabled while the database file of the settings connects and a type is chosen; a hint says the other insertions change too, no confirmation; the Title is then required) also update that record and give every other protector linked to it the record's title, type, height and description (their name, base height and status stay; the remove-areas choice applies to them too; UI only, the commands never update records)); **Delete** asks for confirmation in a modal dialog (warning that its protection areas go too) and erases the selected protector with its protection areas (sharing the `lightning_protector_delete` logic); the toolbar switch toggles the selected protector between active and inactive without confirmation (sharing the `lightning_protector_toggle_active` logic); **From catalog** (enabled while the database file of the settings connects) opens the catalog of its records (search by name, type filter, the selected record's name as the read-only title with its read-only type, protector height and description, an empty-catalog hint pointing to Manage database…) and **Insert on drawing** hides the window and places that protector repeatedly in AutoCAD (insertion point, name, then base height, each placement its own protector) until Esc, then reports how many were inserted (UI only, no command); the calculation-method pages, SN 4.04.03, SO 153-34.21.122-2003 (the same calculation and building, its own sidebar entry, documentation and area method name) and RD 34.21.122-87 (the reliability chosen as **Protection zone type**, zone A ≥ 0.995 or zone B ≥ 0.95, shown as the zone in the areas grid too), offer the **Single rod**, **Double rod**, **Single wire** and **Combined rods** models with their inputs in the main window (single rod: protector with pick; double rod: the pair, each with selector and pick, a protector selected in one position hidden from the other and refused when picked there; single wire: suspension points A and B with the same rules, plus the read-only span length; combined rods: a check list of the active protectors, plus a window selection on the drawing that adds to the checks and a **Select all** button that checks every available one; all: hx, reliability, replace existing) and **Build area**, with **Download documentation** opposite it in the footer (saves the method's documents from `docs/methodologies/<id>/` (`SN_4.04.03-2020`, `SO_153-34.21.122-2003`, `RD_34.21.122-87`), embedded in LP.UI, as a zip archive through a save dialog and reports the saved path or the error; UI only), which builds through the same `SingleRodProtectionAreaBuild` / `DoubleRodProtectionAreaBuild` / `SingleWireProtectionAreaBuild` / `CombinedProtectionAreaBuild` as `lightning_protection_area_single_rod` / `lightning_protection_area_double_rod` / `lightning_protection_area_single_wire` / `lightning_protection_area_combined`; the **Protection areas** page (after the protectors, set apart by separators) lists the areas built in the drawing, one row per build (checkbox with a select-all header, handle, method, area type, reliability, hx, protectors with names) and deletes the checked ones after a confirmation modal (areas built before the per-build id are not listed); the **Settings** entry at the bottom of the sidebar opens the settings page: the **General** tab with the interface language (Русский, the default, or English), and the **Drawing** tab with the drawing scale (the active drawing's annotation scales, the current `CANNOSCALE` selected; no custom or new scales; kept in the drawing through LP.Core `IDrawingSettingsRepository`, never in the settings files) and, below it, the drawing units (exactly mm, cm or m as boxed options, the drawing's `INSUNITS` checked; any other unit checks none and shows a warning that calculations and area building are not guaranteed; only `INSUNITS` changes, existing objects are not scaled) and, below the units, the decimal precision (0–6, a − / input / + stepper on the drawing's `LUPREC`; a drawing above 6 shows a warning; coordinates in the protectors grid and the protector dialog use it, while heights, base heights, hx and span length always show 2 decimals) and, below the precision, the text style (the drawing's own text styles as "name — font", its `TEXTSTYLE` selected and marked current; Apply makes it `TEXTSTYLE` and gives it to every protector attribute and protection area label of the drawing, also on locked layers, keeping their text and placement; new protectors, areas and a replaced block look follow it; kept only in the drawing); **Drop to default** (in the shared footer; resets only the selected tab, disabled on the Drawing tab, whose settings have no defaults) and **Apply** (in the shared footer; applies only the selected tab, enabled while it has changes; the other tabs keep their unapplied changes), which saves the user's settings over the defaults (LP.Core `JsonSettingsStore`) and switches every UI text at once (LP.UI `.resx` resources; LP.Core / LP.Plugin messages and the command prompts stay English) and makes the selected scale current in the drawing; the **Building** tab (the design's «Построение») with the four layer names new protectors and areas are drawn on (protection areas, active protectors, area labels, inactive protectors; defaults `LP_ZONES`, `LP_RODS`, `LP_ZONE_LABELS`, `LP_RODS_INACTIVE` in `defaults.json`, overridden by the user's settings; checked as typed, invalid or repeated names block Apply), which on Apply renames the drawing layers that hold protectors or areas (all or none, refused when the new name is taken) before saving, and renames them back when the save fails; below the layers, the **Lightning protector block** card: the editable block name (`LP_ROD_DEFAULT` by default, kept as `building.protectorBlockName`; protectors are found by this name, and Apply renames the protector block of the active drawing, refused when the name is taken) and its look, the built-in one or a block chosen from the definitions of another drawing (**Browse…** for a `.dwg`, read without opening it; a drawing without blocks only warns; a block whose attribute tags repeat the application's attributes is refused with a request to remove them from the source block and save its drawing; kept as `building.blockSource` with path, block name and handle; **↺ Back to the built-in block**); Apply replaces the look of the drawing's protector block in place, so every protector keeps its handle, attribute values and protection areas, and a drawing without protectors gets the new look on its first insertion (when the source cannot be used then, the built-in look with a warning); the block change is undone when the save fails; the **Database** tab (the last one, after Building) with the SQLite database file (read-only path, **Browse…** for an existing `.sqlite` / `.db` file, the default per-user database when none is chosen) and its connection status ("● Connected · SQLite", or an error for a missing file, one that cannot be opened, or one whose tables do not fit the application (other tables without `lightning_protectors`, or missing columns), without switching to another file; a newly chosen file that does not connect blocks Apply) and **Manage database…** (enabled while the shown file connects), which opens a modal with the records of that file (grid of name, type, height, description; a form under it to add a new record or update or delete the selected one, with field validation (names may repeat), delete without confirmation and a success or error line; written to the file at once, not on Apply); further settings not yet
