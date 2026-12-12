# Release build and MSI installer

This document describes how to build the release version of Lightning Protection and its MSI installer.

The MSI installs the plugin as an Autodesk application bundle for all users of the machine. AutoCAD loads it the first time one of its commands is run (e.g. `lightning_protection_ui`), with no `NETLOAD`.

## Prerequisites

- Windows x64 (the plugin and the installer target Windows only)
- .NET SDK 8.0 or later (`dotnet --list-sdks`)
- .NET Framework 4.8 targeting pack (comes with Visual Studio or the Visual Studio Build Tools, workload ".NET desktop development")
- Access to nuget.org. The build restores the AutoCAD.NET packages, the WiX Toolset SDK (`WixToolset.Sdk` 5.0.2) and its UI and Util extensions. WiX doesn't need to be installed globally.

## Build the MSI

From the repository root:

```powershell
dotnet build src/Lightning_Protection/LightningProtection.Installer/LightningProtection.Installer.wixproj -c Release
```

This one command:

1. builds `LP.Plugin` in Release for both targets, `net48` (AutoCAD 2024) and `net8.0-windows` (AutoCAD 2025+), with `LP.UI` and `LP.Core`;
2. assembles the bundle in `src/Lightning_Protection/LightningProtection.Installer/obj/Release/stage/LightningProtection.bundle/`;
3. packs that bundle into the MSI.

The installer is written to:

```text
src/Lightning_Protection/LightningProtection.Installer/bin/x64/Release/LightningProtection.msi
```

Running the tests first is recommended:

```powershell
dotnet test src/Lightning_Protection/LP.Core.Tests/LP.Core.Tests.csproj
dotnet test src/Lightning_Protection/LP.UI.Tests/LP.UI.Tests.csproj
```

The installer project isn't part of `Lightning_Protection.slnx`, so the everyday Debug build of the solution doesn't start Release builds or WiX.

## Bundle layout

The MSI installs to `%ProgramData%\Autodesk\ApplicationPlugins\LightningProtection.bundle\`:

```text
LightningProtection.bundle/
├── PackageContents.xml
└── Contents/
    ├── Resources/
    │   └── defaults.json
    ├── net48/                 ← AutoCAD 2024
    │   ├── LP.Plugin.dll
    │   ├── LP.UI.dll
    │   ├── LP.Core.dll
    │   ├── LP.Data.dll
    │   ├── Microsoft.Data.Sqlite.dll, SQLitePCLRaw.*.dll, System.* polyfills
    │   ├── runtimes/win-x64/native/
    │   │   └── e_sqlite3.dll
    │   └── ru-RU/
    │       └── LP.UI.resources.dll
    └── net8/                  ← AutoCAD 2025–2026
        ├── LP.Plugin.dll
        ├── LP.Plugin.deps.json
        ├── LP.UI.dll
        ├── LP.Core.dll
        ├── LP.Data.dll
        ├── Microsoft.Data.Sqlite.dll, SQLitePCLRaw.*.dll
        ├── e_sqlite3.dll          ← native SQLite again, where AutoCAD 2025+ finds it (below)
        ├── runtimes/win-x64/native/
        │   └── e_sqlite3.dll
        └── ru-RU/
            └── LP.UI.resources.dll
```

`LP.Plugin.dll` is the module AutoCAD loads, and the other assemblies sit beside it. The SQLite assemblies are the plugin's NuGet dependencies, `Microsoft.Data.Sqlite` 8 for both targets (on `net48` with the `System.*` polyfills it needs; `docs/database.md`); the native SQLite library is shipped for x64 only, like AutoCAD. In `net8` it is also next to `LP.Plugin.dll`: AutoCAD 2025+ loads the bundle's plugin without its `LP.Plugin.deps.json`, so .NET 8 never looks in `runtimes` and only finds the library beside the assembly that imports it (without it, the Database tab reports that `e_sqlite3` cannot be loaded). The UI texts are in `LP.UI.dll` (English) and in one satellite assembly per other language, in a folder named after the language (`ru-RU\LP.UI.resources.dll`); the installer stages every such folder. AutoCAD's own assemblies aren't shipped: AutoCAD supplies them at runtime.

The sources of the non-built files are in `src/Lightning_Protection/LightningProtection.Installer/Bundle/`.

## Supported AutoCAD versions

`PackageContents.xml` maps each AutoCAD release to its assemblies:

| AutoCAD   | Series          | Folder           |
|-----------|-----------------|------------------|
| 2024      | `R24.0`–`R24.3` | `Contents/net48` |
| 2025–2026 | `R25.0`–`R25.1` | `Contents/net8`  |

To support a newer release once it has been tested, raise `SeriesMax` in the `net8` `Components` block and in the top-level `RuntimeRequirements`.

## Versioning

- The version is set in one place only: `Version` in `src/Lightning_Protection/Directory.Build.props`. The assemblies and the MSI read it directly. `Bundle/PackageContents.xml` holds `$(Version)` placeholders for `AppVersion` and each `ComponentEntry` `Version`, and the build fills them in the staged copy. Never write a version there.
- Never change the `UpgradeCode` in `Package.wxs`, or the `ProductCode` / `UpgradeCode` in `PackageContents.xml`. Because of them, a newer MSI replaces the installed version (major upgrade). Installing an older MSI over a newer one is refused.

## Install and uninstall

```powershell
msiexec /i LightningProtection.msi                  # interactive (needs administrator rights)
msiexec /i LightningProtection.msi /qn /norestart   # silent
msiexec /x LightningProtection.msi                  # uninstall
```

The interactive installer shows a welcome page, the progress and a finish page. There is no license page.

### AutoCAD running during setup

Once one of the plugin's commands has run, AutoCAD keeps `LP.Plugin.dll`, `LP.UI.dll` and `LP.Core.dll` loaded and locked until it closes.

- **First install:** no files are replaced, so AutoCAD can stay open. Restart it afterwards so it picks up the new bundle.
- **Upgrade, repair or uninstall (interactive):** if AutoCAD (`acad.exe`) is running, the installer asks you to close every AutoCAD window and click **Retry**, or to cancel. If the files are still in use after that, Windows Installer's "files in use" dialog lists the applications that hold them and offers to close them or to finish after a reboot.
- **Silent (`/qn`):** nothing is asked. Locked files are replaced at the next reboot, and `msiexec` returns 3010 (restart required). Always pass `/norestart`, otherwise Windows Installer may restart the machine by itself. Close AutoCAD before a silent upgrade or uninstall.

The plugin can also be removed from Windows "Apps & features". Restart AutoCAD after installing or uninstalling.

To inspect the MSI's contents without installing it, run an administrative install into a folder:

```powershell
msiexec /a LightningProtection.msi TARGETDIR=C:\Temp\lp-msi /qn
```

## Settings

- **Shared defaults**: `Contents\Resources\defaults.json` in the bundle, which the plugin finds relative to its own folder. It is machine-wide and read-only for users, and is replaced on every upgrade.
- **Per-user settings**: `%AppData%\Autodesk\ApplicationPlugins\LightningProtection\settings.json`. The plugin writes it when the user applies a change on the Settings page, and its values override the defaults. The folder is kept apart from the machine-wide bundle. The MSI never creates or removes it, so a user's settings survive upgrades and uninstalls. The folder name must not end in `.bundle`, because AutoCAD scans `*.bundle` folders under `ApplicationPlugins` as plugins.
- **Format** (both files, every value optional): `{ "schemaVersion": 1, "general": { "language": "ru-RU" }, "building": { "activeProtectorsLayer": "LP_RODS", "inactiveProtectorsLayer": "LP_RODS_INACTIVE", "protectionAreasLayer": "LP_ZONES", "protectionAreaLabelsLayer": "LP_ZONE_LABELS" }, "database": { "path": "D:\\Projects\\LP\\rods_catalog.sqlite" } }`. The `database` section is written only when the user chose a database file other than the default per-user one (`docs/database.md`), and the shipped `defaults.json` has none. Settings are grouped by the section of the Settings page they belong to. A missing value falls back to the defaults file, then to the defaults built into the plugin (`ApplicationSettings.CreateDefault`). A value that cannot be read is ignored with a warning on the Settings page; the user file is never changed until the user applies, and an unreadable one is kept as `settings.json.bak` then.
- **Languages**: `ru-RU` (Русский, the default) and `en-US` (English).
- **Layers** (`building`): the layers new lightning protectors (active and inactive), protection areas and their labels are drawn on. A layer name must be a valid AutoCAD layer name, not `0` or `Defpoints`, and differ from the other three.

## Data

- **Per-user database**: `%LOCALAPPDATA%\Autodesk\ApplicationPlugins\LightningProtection\Data\lightning-protection.sqlite` (SQLite). It is local, not roaming, and kept apart from the settings and the bundle. The MSI never creates or removes it, so the data survives upgrades and uninstalls. The location and its alternatives are in `docs/database.md`. The plugin doesn't store anything there yet.

## Security (SECURELOAD)

The assemblies aren't digitally signed. AutoCAD normally treats the `ApplicationPlugins` folders as trusted locations. If a security warning still appears when AutoCAD loads `LP.Plugin.dll`, add `%ProgramData%\Autodesk\ApplicationPlugins\LightningProtection.bundle\Contents\...` to `TRUSTEDPATHS` (Options → Files → Trusted Locations). Otherwise, choose "Always load".
