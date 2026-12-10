# LP.Core

Project-specific guidance for `LP.Core`. Cross-project rules (build/test commands, solution layout, shared conventions, implementation status) are in the repository root `CLAUDE.md`.

## Language and target

- `netstandard2.0` — **no nullable reference types and no implicit usings**. Write explicit `using` directives and C# 7.3-compatible code.
- Zero external dependencies; never references AutoCAD. LP.Plugin calls the services and draws their `ProtectionArea` results.

## Folder layout

- `Models/` — domain models (see below).
- `Services/` — calculation and block-data services.
- `Interfaces/` — service contract and AutoCAD abstractions.
- `Constants/` — names that must not be hard-coded elsewhere: `LightningProtectorAttributes` (attribute tags, height text prefixes, editable-tag list), `ViewFocusConstants` (fill fraction and minimum view height used when focusing the view), `LayerConstants` (drawing layers: `LightningProtectors` = `L_LP_Lightning_Protectors`, `ProtectionAreas` = `L_LP_Lightning_Protection_Areas`), `ToleranceConstants` (comparison tolerances: `Geometry` for geometric checks such as coincident points, `DisplayedLength` for lengths shown to the centimetre, such as rx on the plugin's area label), `SettingsConstants` (settings schema version; `FileNames`: the defaults and user settings files; `Paths`: the per-user folder under `%AppData%` and the defaults file relative to the plugin assembly folder), `FileConstants` (`Extensions`: the extensions of the temporary file written before it replaces an original and of the backup copy kept of an unreadable one).
- `Helpers/` — generic helpers: `AttributeValueHelper` (`Clean`, `GetValue`, `TryParseNumber`), `ReliabilityHelper` (`ToValue`: 0.900 / 0.990 / 0.999), `EnumHelper` (`GetDescription`: the `[Description]` text of an enum value, its name without one; e.g. the model name of a `ProtectionAreaKind`, "Single rod", "Combined rods"), `FileHelper` (`TryReadJson`: a JSON file into a data contract, false with the reason when it cannot be read; `WriteJson`: a data contract as indented JSON through a temporary file, creating the folder and keeping an unreadable existing file as a backup; `SerializeJson`), `NumberFormatHelper` (`FormatFixed`: a number with exactly the given decimals, invariant culture; LP.UI formats coordinates and metre values through it), `ProtectorNumberHelper` (`GetNextNumber`: one more than the largest valid existing number, 1 when there is none; `Parse`: a typed list of protector numbers and ascending ranges such as `1,2,5-8` → distinct numbers in input order; fails on invalid items, reversed or over-long ranges, or fewer than two numbers).
- `Enums/` — `LightningProtectionReliability`, `CalculationMethod` (calculation methodologies; `SN_4_04_03` only so far), `ProtectionAreaKind` (single rod, single wire, double rod, double wire, combined, each with its `[Description]` model name; stored by name in the plugin's protection area extended data). `SettingsStatus` (the state of the settings page: idle, unsaved changes, saved, failed) is UI state, never stored, so it starts with `Idle = 0` instead of `NotSpecified`. Each starts with `NotSpecified = 0`, the value of an unset field: it is never offered (not in `CalculationMethodOption.All` or its reliabilities), the services and the factory refuse it as unknown, and the plugin does not list an area that stores it. The values are stored by name, never by number, so they may be renumbered.

## Domain Models

Base models in `Models/Base/` (namespace `LP.Core.Models.Base`):
- `Point3D` (X, Y, Z coordinates)
- `Polyline3D` (list of Point3D with IsClosed flag)
- `ProtectionPoint` (Point3D + optional Radius + IsLastPoint flag)
- `ProtectionArea` (list of ProtectionPoint)
- `OutlineVertex` (Point3D + Bulge) — output of `ProtectionOutlineService`
- `OperationResult<T>` — generic result wrapper with IsSuccess/Message/Exception (`Ok(...)` / `Fail(message, exception)`)
- `ViewFocusDto` (extents min/max + view aspect ratio) and `ViewWindow` (centre, width, height) — input and output of `ViewFocusService`

Protector models in `Models/LightningProtectors/<Type>/` (namespace `LP.Core.Models.LightningProtectors.<Type>`):
- `SingleRod/SingleRodLightningProtector` — one position + height
- `SingleRod/SingleRodProtectionArea` — center point + radius at height hx
- `SingleWire/SingleWireLightningProtector` — two pin points with heights
- `SingleWire/SingleWireProtectionArea` — two pin points with radii
- `DoubleRod/DoubleRodLightningProtector` — two SingleRodLightningProtectors (composite)
- `DoubleRod/DoubleRodProtectionArea` — both rod areas + zone parameters (h0, r0, L, Lmax, Lc, hc, IsCombined, rc, rcx, lx1, lx2); the radius rx of each rod is in its rod area
- `Combined/CombinedProtectionAreas` — result of the combined calculation: `Pairs` (`CombinedPair`: the indices of two rods in the input list and their double rod `ProtectionArea`), `SkippedPairs` (`CombinedSkippedPair`: indices, `IsBeyondLmax`, message) and `UnpairedIndices` (rods in no pair)
- `DoubleWire/DoubleWireLightningProtector` — two SingleWireLightningProtectors (composite)
- `Block/` — lightning protector block data: `LightningProtectorBlockData`, `LightningProtectorBlockCreateDto`, `LightningProtectorBlockUpdateDto` (input of `LightningProtectorBlockService.Update` and `ILightningProtectorRepository.Update`), `LightningProtectorInsertDto` (create values plus the position, input of `ILightningProtectorRepository.Insert`), `LightningProtectorTypeOption` (name, description and display name of a protector type: the name is written to the drawing, the display name defaults to it and is set by the UI to its translation; `All` is the fixed list of five types, hard-coded until the types come from the database, used by the UI protector dialog and the insert command), `LightningProtectorListEntry` (block data with its insertion point and, for paper space, its layout name; one row of the UI table)

Calculation models in `Models/Calculation/` (namespace `LP.Core.Models.Calculation`):
- `CalculationMethodOption` — a methodology offered to the user: `Method`, `Code` (short, without the year, e.g. `SN 4.04.03`), `Name` (full, e.g. `SN 4.04.03-2020`), `Country` (e.g. `BY`), `Year`, `Description` and the `Reliabilities` it supports; `All` is the fixed list (SN 4.04.03 only). A new methodology adds a `CalculationMethod` value, an entry here and a case in `LightningProtectionServiceFactory`.

Settings models in `Models/Settings/` (namespace `LP.Core.Models.Settings`):
- `ApplicationSettings` — the application settings (`Language` so far); `CreateDefault()` holds the built-in defaults, the fallback when `defaults.json` is missing or has no value. A new setting is a property here, a member of its section DTO and a line in `JsonSettingsStore.Overlay` / `Save`, plus its value in the installer's `defaults.json`.
- `DrawingScaleList` — the annotation scale names of a drawing (in the drawing's order) and its current scale; drawing state, not part of `ApplicationSettings`.
- `DrawingUnitOption` — a drawing unit offered by the Drawing settings: `Code` (`mm`, `cm`, `m`) and the English `Name` (LP.UI shows its own texts); `All` is the fixed list, `Find` matches a code ignoring case.
- `DrawingUnits` — the units of a drawing: `Current`, the code of a supported unit or null for any other unit, and `Name`, the drawing's own name of the unit (e.g. `Inches`, `Unitless`) for the warning; drawing state, not part of `ApplicationSettings`.
- `DrawingPrecision` — the supported decimal places of a drawing's linear units (`LUPREC`): `Min` 0 to `Max` 6, `IsSupported`; drawing state, not part of `ApplicationSettings`.
- `LanguageOption` — a UI language offered to the user: `Code` (`ru-RU`, `en-US`) and `DisplayName` (in its own language); `All` is the fixed list, `Find` matches a code ignoring case. A new language also needs its `Strings.<code>.resx` in LP.UI.
- `SettingsFileDto` / `GeneralSettingsDto` — the JSON shape of both settings files (`DataContractJsonSerializer`, every member optional): `{ "schemaVersion": 1, "general": { "language": "ru-RU" } }`, one object per section of the Settings page.

`ProtectionArea` convention: `Radius == null` → straight segment starts at the point; `Radius` set → arc of that radius starts at the point; `IsLastPoint == true` closes the outline, and a following point starts the next outline of the same area (the double rod above hc has one per rod; `ProtectionOutlineService.GetOutlines` splits them); a single closed point with a radius is a circle.

## Calculation Pipeline (SN 4.04.03)

All calculation services follow the same pattern:

1. Service exposes a static `Calculate()` method that returns `OperationResult<T>`; bodies are wrapped in try/catch and exceptions are converted to `Fail` — keep this convention
2. Protected cone model: cone height `h0`, base radius `r0`, protection radius at height hx: `rx = r0 * (h0 - hx) / h0`
3. Three lightning protection reliability levels: 0.900, 0.990, 0.999 (`LightningProtectionReliability.P0_900 / P0_990 / P0_999`)
4. Height-dependent coefficients for three ranges: 0-30m, 30-100m, 100-150m (max 150m). The coefficients come directly from the standard's tables — change them only against the standard
5. Validation: protector height `> 0` and `<= 150` m; `hx >= 0` and `hx < h` (for double rod: less than both heights)

Service implementations (`Services/SN_4_04_03/`):
- `SingleRodProtectionService` — Table 10.1: single rod (fully implemented). `CalculateConeHeight` / `CalculateConeBaseRadius` are reused by the double-rod service.
- `SingleWireProtectionService` — Table 10.2: single wire (fully implemented; coefficients per СО 153-34.21.122-2003: h0 = 0.75h for P = 0.999 up to 30 m, 7.14e-4 in r0 for P = 0.990 from 30 to 100 m). Fails when hx leaves a zero radius at either pinning point (hx at or above its cone height h0), since a wire area needs both arcs. Also has `GetProtectionArea()` that computes external tangent lines between two circles (always the 4-point outline).
- `DoubleRodProtectionService` — Tables 10.1 and 10.3, formulas 10.1–10.6: double rod (fully implemented). `Calculate()` averages `h0`/`r0` (`rc = r0`), takes the smaller `Lmax`/`Lc` of the two rods, derives `hc` and the section parameters (`rcx` below hc; `lx1`/`lx2` along the line of centres at or above hc), and fails when neither rod has a radius at hx. `GetProtectionArea()` returns one `ProtectionArea` and fails when L > Lmax (the protectors do not work together; build single-rod areas): one outline below hc (the circles rx1, rx2 joined on each side by tangent lines through the point at rcx from the middle, or by the common tangent when that point is inside a circle); at or above hc one closed outline per rod in the same point list (its circle drawn out by tangent lines to the point at lx on the axis, or just the circle). A rod with no radius at hx is left out, or is a corner of the combined outline.
- `CombinedProtectionService` — `GetCombinedProtectionAreas()`: the double rod area (`DoubleRodProtectionService.Calculate` + `GetProtectionArea`) of every pair of a list of rods; pairs beyond Lmax or without an area at hx are skipped (with their message), and it fails with fewer than two rods or when no pair gives an area. The union of the pair areas is left to the plugin.
- `LightningProtectionService` — orchestrator implementing `ILightningProtectionService`. Wraps the static services; `GetSingleRodProtectionArea` fails when hx is at or above the cone height `h0` (radius 0 — no area to draw), while `SingleRodProtectionService.Calculate` still returns radius 0 there for the double-rod service; the double wire method throws `NotImplementedException`.
Other services (`Services/`):
- `LightningProtectionServiceFactory` — `Create(CalculationMethod)` returns the `ILightningProtectionService` of a methodology (`OperationResult`, fails for an unsupported one).
- `GeometryService` — static 2D helpers: Get2DDistance, GetAngleToHorizontal, GetTangentDeviationAngle, GetTangentPoint (tangent point from an external point to a circle) (Z is ignored).
- `ProtectionOutlineService` — `GetOutlines(ProtectionArea)`: an area → its closed outlines (split after each `IsLastPoint`); `ToVertices(ProtectionArea)`: one outline → polyline vertices with bulges (`OutlineVertex`). A `ProtectionPoint` stores only the arc radius, so an arc after a straight segment is taken tangent to it (exact for the single-wire outline), otherwise as the minor arc bulging away from the centroid of the points. Fails when a radius is shorter than half its chord. Used by the plugin's `ProtectionAreaDrawer`.
- `ViewFocusService` — `CalculateFocusWindow`: a view window centred on given extents, sized so they fill a fixed share of the view at the view's aspect ratio (validated `OperationResult<ViewWindow>`).
- `JsonSettingsStore` — `ISettingsStore` over two JSON files: the defaults (`defaults.json` of the bundle, `GetDefaultsPath`) and the user's settings (`GetUserSettingsPath`, `%AppData%\Autodesk\ApplicationPlugins\LightningProtection\settings.json`). `LoadDefaults` overlays the defaults file on `ApplicationSettings.CreateDefault()`, `Load` the user file on top; a missing file is not an error, an unreadable file or an unsupported value is ignored and reported in the result message (a warning), and the files are never changed by a load. `Save` validates and writes the user file through `FileHelper.WriteJson` (temporary file, an unreadable user file kept as `settings.json.bak`); reading goes through `FileHelper.TryReadJson`.
- `LightningProtectorBlockService` — data rules of the lightning protector block: block name (its layer is in `LayerConstants`), validation limits, numbering (through `ProtectorNumberHelper.GetNextNumber`), protector height above ground for calculations (`GetProtectorHeight` = height + optional base height), `Create` / `Update` (validated `OperationResult<LightningProtectorBlockData>`), and conversion to/from attribute values (`ToAttributeValues` / `FromAttributeValues`).

## Key Interfaces (`Interfaces/`)

- `ILightningProtectionService` — main service contract (single rod, single wire, double rod, combined double rods, double wire)
- `ILightningProtectorRepository` — source of lightning protectors for the UI: the source name, `GetAll` (protectors ordered by number), `Focus` (show one protector by number; the message describes the outcome), `Insert` (add a protector from a `LightningProtectorInsertDto`, numbered and active), `Update` (change the values of a protector by number from a `LightningProtectorBlockUpdateDto`, never its position), `Delete` (remove a protector by number), `PickPosition` (let the user pick a position), `PickProtector` (let the user pick a protector; returns its number) and `PickProtectors` (let the user select several protectors; returns their numbers). Implemented by LP.Plugin for the active drawing and by LP.UI.App without a drawing
- `IProtectionAreaRepository` — protection areas for the UI: `CountSingleRodAreas` (single-rod areas of a protector, by number), `BuildSingleRod` (build a single-rod area from a `Models/ProtectionAreas/SingleRodProtectionAreaBuildDto`: number, hx, reliability, method, remove existing; returns the outcome text), `CountDoubleRodAreas` (double-rod areas of two protectors, by numbers, in either order) and `BuildDoubleRod` (build a double-rod area from a `Models/ProtectionAreas/DoubleRodProtectionAreaBuildDto`: both numbers, hx, reliability, method, remove existing; returns the outcome text), `CountSingleWireAreas` / `BuildSingleWire` (the same for the wire between two protectors, from a `Models/ProtectionAreas/SingleWireProtectionAreaBuildDto`), `GetSpanLength` (horizontal distance in metres between two protectors, by numbers) and `CountCombinedAreas` / `BuildCombined` (combined areas linked to exactly a set of protectors, and one combined area of them from a `Models/ProtectionAreas/CombinedProtectionAreaBuildDto`: the numbers, hx, reliability, method, remove existing), `GetAll` (every area built in the source, one `Models/ProtectionAreas/ProtectionAreaListEntry` per build: build id, handle, method, kind, reliability, hx and its protectors as `ProtectionAreaProtectorEntry` number and name) and `Delete` (deletes the areas with the given build ids; returns how many). Implemented by LP.Plugin for the active drawing and by LP.UI.App without a drawing

- `ISettingsStore` — application settings: `LoadDefaults`, `Load` (the user's over the defaults; a message is a warning) and `Save` (the user's settings). Implemented by `JsonSettingsStore`, used by LP.UI's settings page; LP.Plugin and LP.UI.App create it with their paths
- `IDrawingSettingsRepository` — settings of the active drawing, kept in the drawing and never in the settings files: `GetScales` (the drawing's annotation scales and the current one, as `DrawingScaleList`) and `SetCurrentScale` (an existing scale only), `GetUnits` (as `DrawingUnits`) and `SetUnits` (a `DrawingUnitOption` code only), `GetPrecision` (the raw decimal places, also out of range) and `SetPrecision` (`DrawingPrecision.IsSupported` values only). Implemented by LP.Plugin `AcadDrawingSettingsRepository`, used by the Drawing tab of LP.UI's settings page

## Tests

Unit tests are in `LP.Core.Tests` (`net8.0`, xUnit, implicit usings and nullable), mirroring this project's folders (`Services/`, `Services/SN_4_04_03/`, `Helpers/`).
