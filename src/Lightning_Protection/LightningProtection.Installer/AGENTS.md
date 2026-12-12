# LightningProtection.Installer

Project-specific guidance for `LightningProtection.Installer`, the WiX project that packs the release MSI. Cross-project rules are in the repository root `CLAUDE.md`. The user-facing build steps are in `docs/release-build.md`.

## Project

- `LightningProtection.Installer.wixproj` uses the WiX v5 MSBuild SDK (`WixToolset.Sdk/5.0.2`, restored from NuGet; no global WiX install), `Platform` x64, output `bin/x64/<Configuration>/LightningProtection.msi`.
- It isn't in `Lightning_Protection.slnx`. Build it on its own: `dotnet build LightningProtection.Installer/LightningProtection.Installer.wixproj -c Release`.
- The `StageBundle` target (before build):
  1. restores and builds `LP.Plugin` for both targets in the same configuration;
  2. clears `obj/<Configuration>/stage/`;
  3. copies `Bundle/**` there, plus the plugin's `*.dll` from `bin/<Configuration>/net48` into `Contents/net48`, and its `*.dll` and `LP.Plugin.deps.json` from `bin/<Configuration>/net8.0-windows` into `Contents/net8` (no `.pdb`), and the satellite assemblies of the UI texts (`<language>\*.resources.dll`, e.g. `ru-RU\LP.UI.resources.dll`) of each target into the same language folder there, and the native SQLite library of each target (`runtimes\win-x64\native\e_sqlite3.dll`, x64 only) into the same `runtimes\win-x64\native\` path there, and for `net8` also into `Contents/net8` itself, beside `LP.Plugin.dll` (AutoCAD 2025+ loads the plugin without its deps.json, so .NET 8 does not look in `runtimes\`; without that copy the Database tab reports that `e_sqlite3` cannot be loaded). The `*.dll` glob takes the plugin's NuGet dependencies too (`Microsoft.Data.Sqlite` and SQLitePCLRaw of `LP.Data`); LP.Plugin copies them to its `net8.0-windows` output through `CopyLocalLockFileAssemblies`.
  
  The `BundleDir` preprocessor variable points at the staged `LightningProtection.bundle`.
- `SuppressIces` in the `.wixproj` turns off ICE60 only: the native `e_sqlite3.dll` has a file version but no language, which ICE60 reports for each of its copies. The language plays no part in upgrades (they compare versions), and a `DefaultLanguage` on the file only trades ICE60 for WIX1101. Don't suppress other ICEs without the same kind of reason.
- `Package.wxs`: a per-machine package that installs into `CommonAppDataFolder\Autodesk\ApplicationPlugins\LightningProtection.bundle`. A WiX v5 `<Files Include="$(var.BundleDir)**" />` harvests the staged tree. It has a `MajorUpgrade` and an embedded cab. `Version` comes from `Directory.Build.props`.
  - UI: a custom `LightningProtectionUI`, which is `WixUI_Minimal` with `WelcomeDlg` instead of `WelcomeEulaDlg`, so there is no license page (`WixToolset.UI.wixext`). It keeps the `FilesInUse` / `MsiRMFilesInUse` dialogs.
  - `util:CloseApplication` for `acad.exe` (`WixToolset.Util.wixext`): it prompts the user to close AutoCAD (Retry / Cancel), but only on upgrade, repair or uninstall (`Installed OR WIX_UPGRADE_DETECTED`). It never closes AutoCAD itself and never asks for a reboot. A silent install isn't prompted: locked files are replaced at the next reboot.

## Bundle sources

- `Bundle/PackageContents.xml`: the Autodesk manifest, with one `Components` block per target: `net48` for `R24.0`–`R24.3`, `net8` for `R25.0`–`R25.1`. Each block loads `LP.Plugin.dll` on demand: `LoadOnCommandInvocation` with a `Commands` list (group `LIGHTNING_PROTECTION`). Both lists must hold every command in `LP.Plugin/Constants/CommandNames.cs`: when a command is added, renamed or removed, update both blocks, or AutoCAD won't know the command before the plugin is loaded. When the assembly name or a folder changes, update `ModuleName`.
- `Bundle/Contents/Resources/defaults.json`: the shared default settings, read by LP.Core `JsonSettingsStore` (format in `docs/release-build.md`). A value changed here must match the default of `ApplicationSettings.CreateDefault` unless the change is intended, since the class default is the fallback when the file is missing.
- The per-user settings are `%AppData%\Autodesk\ApplicationPlugins\LightningProtection\settings.json` (never a `*.bundle` name), written by the plugin. The MSI doesn't touch that folder, nor the per-user database folder `%LocalAppData%\Autodesk\ApplicationPlugins\LightningProtection\Data\` (`docs/database.md`).

## Rules

- `Version` lives only in `src/Lightning_Protection/Directory.Build.props`. In `Bundle/PackageContents.xml`, `AppVersion` and each `ComponentEntry` `Version` stay `$(Version)` placeholders. At the end of `StageBundle`, an `XmlPoke` writes the real version into the staged copy. Never write a version into the source file.
- Never change the GUIDs: `UpgradeCode` in `Package.wxs`, and `ProductCode` / `UpgradeCode` in `PackageContents.xml`.
- `Directory.Build.props` is imported by every project, including tests and this one. Keep it to metadata properties.
