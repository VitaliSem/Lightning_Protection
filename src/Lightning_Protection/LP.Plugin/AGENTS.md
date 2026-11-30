# LP.Plugin

Project-specific guidance for `LP.Plugin`, the AutoCAD plugin. Cross-project rules (build/test commands, solution layout, shared conventions, implementation status) are in the repository root `CLAUDE.md`.

## Targets and compatibility

SDK-style, multi-target `net8.0-windows;net48`, `UseWPF` (to host the LP.UI window):
- `net48` → `AutoCAD.NET` NuGet package **24.3.0** (AutoCAD 2024)
- `net8.0-windows` → `AutoCAD.NET` **25.0.0** plus an explicit `AutoCAD.NET.Core` **25.0.0** (AutoCAD 2025+). `AutoCAD.NET` 25.0.0 declares a dependency on the unpublished `AutoCAD.NET.Core 25.0.0-V058`, so Core is pinned directly and `NU1608` is suppressed.
- all with `ExcludeAssets=runtime` (AutoCAD supplies the DLLs at load time)
- references LP.Core and LP.UI
- `LangVersion 12`, `ImplicitUsings` and `Nullable` enabled

Code must compile for both targets:
- prefer `Autodesk.AutoCAD.ApplicationServices.Core.Application` (AcCoreMgd, aliased `AcApp`); use the full `ApplicationServices.Application` (AcMgd) only for what Core lacks, such as `ShowModelessWindow`;
- C# 12 syntax is fine, but avoid runtime-dependent features missing in net48 (records/`init`, `required`, `Index`/`Range`, default interface members) and BCL APIs absent in net48 (`Math.Clamp`, `ArgumentNullException.ThrowIfNull`, `string.Contains(char)`, `[NotNullWhen]` and other nullable attributes);
- use `#if NET8_0_OR_GREATER` for version-specific code.

## Folder layout

- `Acad/` — generic AutoCAD API helpers adapted from the `autocad-api` skill: `BlockHelper` (definitions, inserts, references), `BlockAttributeHelper` (attribute definitions and references, reading and writing values), `LayerHelper`, `ScaleHelper`, `PromptHelper` (reusable `TryGet...` editor prompts for commands), `ViewHelper` (layout switching, entity extents, zooming the current view to a WCS window), `UnitsHelper` (metres → drawing units from `INSUNITS`), `XDataHelper` (registering an application, reading and writing its extended data).
- `Drawing/` — domain drawing code, one subfolder (and namespace) per subject:
  - `Drawing/LightningProtectors/` (`LP.Plugin.Drawing.LightningProtectors`) — the protector block definition, insert / update / toggle / delete / focus, locating protector references (`LightningProtectorFinder`), `AcadLightningProtectorRepository` (the drawing as LP.Core `ILightningProtectorRepository` for the UI).
  - `Drawing/ProtectionAreas/` (`LP.Plugin.Drawing.ProtectionAreas`) — ProtectionArea → AutoCAD entities (`ProtectionAreaDrawer`, circles only so far), building protection areas (`SingleRodProtectionAreaBuild`), the area label (`ProtectionAreaLabel`), the extended data layout of an area (`ProtectionAreaXData`: `Create` / `Read`) and locating a protector's areas (`ProtectionAreaFinder.FindByProtector`).
- `Commands/` — `[CommandMethod]` classes; each has a `<Name>Prompts` class holding its prompt texts and prompt DTOs in `Commands/Prompts/` (`LP.Plugin.Commands.Prompts`), also used by drawing code that prompts (e.g. `AcadLightningProtectorRepository.PickPosition`); `CommonPrompts` holds builders shared by them (`KeywordPrompt`: `Label [a/b/c] <default>: `, `<none>` without a default; `YesNoPrompt` + `IsYes` for Yes/No questions, read with `PromptHelper.TryGetKeyword`).
- `Models/` — DTOs: `LayerDto`, `BlockDefinitionDto`, `AttributeDefinitionDto`, `BlockInsertDto`, `TextPromptDto`, `NumberPromptDto`, `KeywordPromptDto`, `LightningProtectorReferenceDto`, `SingleRodProtectionAreaDto`.
- `Constants/` — names that must not be hard-coded elsewhere: `AcadConstants` (AutoCAD key names such as object context collections, the `LP_PROTECTION_AREA` extended data application) and `CommandNames` (names of `[CommandMethod]` commands, grouped in nested classes by command class: `LightningProtector`, `ProtectionArea`, `UserInterface`).

Methods that would take more than 3 parameters take a DTO instead.

## Lightning protector block and commands

- `lightning_protector_insert` (`Commands/LightningProtectorCommands`) inserts the annotative block `B_LP_Lightning_Protector` (layer `L_LP_Lightning_Protectors`, created on demand by `Drawing/LightningProtectors/LightningProtectorBlock`). Data rules (names, numbering, validation, attribute conversion) come from LP.Core: `LightningProtectorBlockService`, `Constants/LightningProtectorAttributes`, `Helpers/AttributeValueHelper`. The type is chosen from the keywords of LP.Core `LightningProtectorTypeOption.All` (the type names without spaces, e.g. `AirRod`; Enter leaves it empty; `LightningProtectorPrompts.TypeKeywords` / `TypeFromKeyword`), and the stored value is the type name. The insertion itself (definition, numbering, validation, block reference in the current space) is `Drawing/LightningProtectors/LightningProtectorInsert.Insert`, shared with the UI window's add dialog; the caller commits the transaction on success.
- `lightning_protector_edit` (same class) finds a protector block by its `NUMBER` attribute and edits every other attribute (name, title, type, height, base height, description, is active), using the current values as prompt defaults: Enter keeps a value, and `.` (`PromptHelper.ClearTextInput`) clears an optional one (texts and base height). Only attribute texts change; the reference's placement is untouched. Finding, validating and writing are `Drawing/LightningProtectors/LightningProtectorUpdate.Update`, shared with the UI window's edit dialog; the caller commits the transaction on success.
- `lightning_protector_toggle_active` (same class) finds a protector block by its `NUMBER` attribute and flips only its `IS_ACTIVE` attribute. The new value comes from `LightningProtectorBlockService.ToggleActive`, which parses the status strictly (`true`/`false`, blank counts as inactive) and fails when the attribute is missing or cannot be interpreted; find, toggle and write happen in one transaction, so any failure leaves the drawing unchanged. Finding, toggling and writing are `Drawing/LightningProtectors/LightningProtectorToggleActive.Toggle`, shared with the UI window's active switch; the caller commits the transaction on success.
- `lightning_protector_delete` (same class) finds a protector block by its `NUMBER` attribute, asks for a Yes/No confirmation (default No; the name is read from the raw attribute so a protector with invalid attributes can still be deleted) and erases only that block reference. Finding and erasing are `Drawing/LightningProtectors/LightningProtectorDelete.Delete` (no attribute validation), shared with the UI window's delete action; the caller commits the transaction on success. The block definition is never erased or purged, even after the last reference is deleted.
- `lightning_protector_focus` (same class) asks for a number and runs `Drawing/LightningProtectors/LightningProtectorFocus.Focus`, which finds the protector block by its `NUMBER` attribute, makes the Model tab or the layout that owns it current (paper space on a layout), zooms so the block's extents fill a fixed share of the view (window size from LP.Core `ViewFocusService`), and leaves the block selected (`CommandFlags.Redraw` keeps the implied selection). It warns when the block's layer is off or frozen; the drawing itself is never modified. `LightningProtectorFocus` returns its messages as an `OperationResult<string>` and is shared with the UI window's go-to-drawing button.
- `Drawing/LightningProtectors/LightningProtectorFinder` locates protector references: `FindAll` (attribute values, insertion point and, for paper space, the layout name), `GetExistingNumbers`, and `FindByNumber` (returns `OperationResult<LightningProtectorReferenceDto>`, failing with a ready message when the number is missing or duplicated). Reuse it in any command that works on a protector by its number (edit, delete, …).
- Command pattern: get the active document via `AcApp.DocumentManager.MdiActiveDocument`, collect input with `PromptHelper` before opening a transaction, check every `OperationResult` and print its `Message`, and catch `Autodesk.AutoCAD.Runtime.Exception` and `System.Exception` separately.

## Protection area commands

- `lightning_protection_area_single_rod` (`Commands/ProtectionAreaCommands`) asks for the calculation method (keywords from LP.Core `CalculationMethodOption.All`, Enter takes the first, currently `SN_4_04_03`), the protector number, the protected height `hx` (m, ≥ 0, Enter = 0) and the reliability (keywords `P900`/`P990`/`P999` from the method's `Reliabilities`, Enter = `P900`). The method's service comes from `LightningProtectionServiceFactory`; no formulas live in the plugin.
- `Drawing/ProtectionAreas/SingleRodProtectionAreaBuild.Build` does the work in the caller's transaction (the caller commits on success): finds the protector with `LightningProtectorFinder.FindByNumber`, refuses one on a layout (model space only) or inactive, takes the rod height as height + base height (`LightningProtectorBlockService.GetProtectorHeight`), calculates with `GetSingleRodProtectionArea`, and draws the circle on `L_LP_Lightning_Protection_Areas` (created on demand, refused when locked). The radius is converted from metres with `UnitsHelper` (a drawing without units is taken as metres, with a warning).
- Each area entity carries extended data of `LP_PROTECTION_AREA` on itself (the protector block is not changed): protector block handle (1005, the link — survives renumbering and is remapped on copy), number (1071), hx (1040), reliability and method names (1000).
- Each area gets an annotative MText label (`ProtectionAreaLabel`: 2.5 paper height, sized for the current CANNOSCALE before it is made annotative, and given every scale of the drawing's list so it follows CANNOSCALE changes) on the same layer: one value per line — method name, protector name (`#number` when empty), Pз, hx, rx. Its top-left corner touches the circle at its bottom right (−45°), so the text stays outside. The label carries the same extended data as its area, so it is removed together with it; `ProtectionAreaFinder` marks it (`IsLabel`) and the remove question counts areas only.
- When the protector already has areas (any hx and reliability, matched by block handle), the command lists them and asks Yes/No (Enter = Yes) whether to remove them; No keeps them so areas of different reliabilities or heights can be compared. The answer goes to `Build` as `SingleRodProtectionAreaDto.RemoveExisting`, and removal happens in the same transaction as the new area.

## UI window

- `lightning_protection_ui` (`Commands/UserInterfaceCommands`) opens the LP.UI `MainWindow` as a modeless window (`Application.ShowModelessWindow`, AcMgd). One window per session: running the command again restores and activates it.
- The window gets a `Drawing/LightningProtectors/AcadLightningProtectorRepository`, which always works on the *active* document. The window is modeless, so every drawing access takes `doc.LockDocument()`, and AutoCAD does not redraw after a change made from it: `Insert`, `Update`, `Delete` and `ToggleActive` go through `ChangeDrawing`, which commits on success and then flushes the graphics and updates the screen.
  - `GetAll` reads all protector references (model space and layouts) with `LightningProtectorFinder.FindAll` and `LightningProtectorBlockService.FromAttributeValues`, ordered by number. A required attribute (number, height) is assumed valid; a reference that still cannot be read is left out so it cannot break the table. Optional attributes that are not set come back as empty values.
  - `Focus` runs `LightningProtectorFocus.Focus` and then hands the keyboard to the drawing view (`Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView`).
  - `Insert` runs `LightningProtectorInsert.Insert` under the document lock (the add dialog); the position is a WCS point of the current space.
  - `PickPosition` hands the keyboard to the drawing view and prompts for the insertion point (`PromptHelper.TryGetPoint`, UCS → WCS); the UI hides its windows meanwhile.
  - `Update` runs `LightningProtectorUpdate.Update` under the document lock (the edit dialog); only the editable attributes change, never the position.
  - `Delete` runs `LightningProtectorDelete.Delete` under the document lock (after the UI delete confirmation).
  - `ToggleActive` runs `LightningProtectorToggleActive.Toggle` under the document lock (the active switch, no confirmation).
- The window refreshes whenever it is activated, so switching drawings shows up when the user returns to it.

## AutoCAD API reference

AutoCAD API patterns (transactions, layers, polylines with bulges, text, blocks/attributes, annotative scales) and ready-made helpers are in the `autocad-api` skill: `.claude/skills/autocad-api/SKILL.md`.
