---
name: semver
description: Semantic Versioning (SemVer 2.0.0) rules for Lightning Protection — what MAJOR.MINOR.PATCH mean, how they apply to this AutoCAD plugin (commands, drawing data, installer) and the pre-1.0 phase, and where the version lives (only Directory.Build.props; the assemblies, the MSI and PackageContents.xml take it from there). Use at the end of every task to decide and apply the version bump, or whenever the version, a release or the MSI is discussed.
---

# Semantic Versioning

The project follows [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html). A version is `MAJOR.MINOR.PATCH`, three non-negative integers without leading zeros, e.g. `0.3.0`.

## MAJOR.MINOR.PATCH

| Part      | Increase when…                                                     | Reset            |
|-----------|--------------------------------------------------------------------|------------------|
| **MAJOR** | a change is **incompatible**: users or existing drawings break     | MINOR and PATCH to 0 |
| **MINOR** | functionality is **added** in a backward-compatible way            | PATCH to 0       |
| **PATCH** | only backward-compatible **fixes** (behaviour corrected, nothing added) | —           |

Core rules from the specification:
- A released version is immutable: changes ship as a new version, never by rebuilding an old one.
- Each part only ever grows by 1, and resetting the lower parts is mandatory (`1.4.2` → `1.5.0`, `1.5.0` → `2.0.0`).
- Precedence compares MAJOR, then MINOR, then PATCH numerically: `0.9.0` < `0.10.0` < `1.0.0`.
- Marking functionality as deprecated (still working) is a MINOR change; removing it later is MAJOR.
- SemVer also allows pre-release (`1.0.0-beta.1`) and build metadata (`1.0.0+abc`), but **this project doesn't use them** (see the MSI constraints below).

## What the "public API" is here

SemVer is defined against a public API. For this plugin, compatibility means everything a user or a saved drawing depends on:
- **AutoCAD commands**: the names in `LP.Plugin/Constants/CommandNames`, their prompts' keywords and defaults, what they draw.
- **Drawing data**: the protector block (`LP_ROD_DEFAULT` by default; the name and look are user settings) and its attribute tags, the default layers `LP_RODS`, `LP_RODS_INACTIVE`, `LP_ZONES`, `LP_ZONE_LABELS` (the names are user settings; protectors and areas are found by block name and extended data, not by layer), the `LP_PROTECTION_AREA` extended data layout (keys, kinds, build id). Drawings made with an older version must keep working.
- **Calculation results**: the SN 4.04.03 radii and outlines that LP.Core produces for the same inputs.
- **Installation**: the bundle path `%ProgramData%\Autodesk\ApplicationPlugins\LightningProtection.bundle`, the supported AutoCAD versions, `defaults.json` and the per-user settings folder `%AppData%\Autodesk\ApplicationPlugins\LightningProtection\` and their formats.

Internal code (class names, helpers, the UI's view models, tests) isn't public. Refactoring it alone is never MAJOR or MINOR.

## Classifying a change

| Change | Part |
|--------|------|
| Renamed or removed command; a block, attribute tag, layer or extended data key renamed or removed; older drawings no longer read; settings file format changed without migration; an AutoCAD version dropped | **MAJOR** |
| New command, new protection area model, new UI page or dialog, new option or setting, new supported AutoCAD version, new installer capability | **MINOR** |
| Bug fix, wrong calculation corrected to the standard, UI layout or text fix, performance improvement | **PATCH** |
| Docs, tests, build scripts or refactoring only, with no change in behaviour | **PATCH** (every task bumps the version, see below) |

When a task contains several kinds of change, the highest one wins (a feature plus a fix → MINOR).

## Before 1.0.0 (the current phase)

Major version zero (`0.y.z`) is initial development: per the specification, anything may change at any time and the public API isn't stable yet. While the project is in `0.y.z`, MINOR marks only big steps and everything else is PATCH:
- a **big change** → **MINOR** (`0.3.4` → `0.4.0`): a new page in the sidebar, or a whole new kind of functionality (e.g. database support, a new calculation method); an incompatible change too;
- a **small change** → **PATCH** (`0.3.4` → `0.3.5`): an addition or change within an existing page or tab (e.g. a new setting or card on a settings tab, a new field or option in a dialog, a new protection area model on an existing method page, a new command for an existing feature), and every fix or change with no new behaviour.

These rules replace the "Classifying a change" table while in `0.y.z`: something listed there as MINOR is PATCH here unless it is a big change. If it's unclear whether a change is big, ask the user.

Version `1.0.0` is the first public stable release. Only the user decides when to make it; never move to `1.0.0` on your own.

## Applying the bump

At the end of every task, bump the version **once**: one bump per task, not per commit and not per file.

A task is the whole user story of the current branch (e.g. `userstory/s-72-…`), including every follow-up request and fix made for it, in the same conversation or later. Never bump again for a follow-up:
- Compare the `Version` with the one on `master` (`git show master:src/Lightning_Protection/Directory.Build.props`). If the branch already changed it, the task's bump is done: leave the version as it is.
- Only when a follow-up raises the task's kind (e.g. a PATCH task gets a MINOR change) is the version recomputed, from the version on `master`, never from the branch's already bumped one (`master` 0.4.4, branch 0.4.5, then a MINOR change → 0.5.0, not 0.5.1).
- On `master` itself, or without a branch for the task, a follow-up request in the same conversation is part of the same task as well.

1. Read the current `Version` in `src/Lightning_Protection/Directory.Build.props`, and the one on `master` (see above).
2. Classify the task's changes with the tables above, taking the highest kind and the pre-1.0 rule into account.
3. Write the new version in `<Version>` of `src/Lightning_Protection/Directory.Build.props`, and **nowhere else**. The other places take it from there:
   - the assemblies' version attributes, through the SDK;
   - the MSI `ProductVersion`, through the `ProductVersion` define of the installer project;
   - `AppVersion` and each `ComponentEntry` `Version` in `LightningProtection.Installer/Bundle/PackageContents.xml`. They stay `$(Version)` placeholders in the source and are filled in the staged bundle when the installer is built. Never replace the placeholders with a number. `SchemaVersion="1.0"` there is the manifest format, not the app version.
4. In the task summary, state the old and new version and why (e.g. "0.3.0 → 0.4.0: new combined area command").

If the classification is unclear (e.g. whether a change breaks old drawings), ask the user instead of guessing.

## MSI constraints

- The Windows Installer `ProductVersion` must be numeric: `MAJOR.MINOR.PATCH` with MAJOR and MINOR ≤ 255 and PATCH ≤ 65535. A pre-release or build suffix breaks the WiX build, which is why the project doesn't use them.
- Windows Installer compares only the first three parts, so every release must differ in MAJOR, MINOR or PATCH for the MSI major upgrade to replace the installed version.
- Never change the GUIDs (`UpgradeCode` in `Package.wxs`, `ProductCode` / `UpgradeCode` in `PackageContents.xml`) when bumping the version.
