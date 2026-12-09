# LP.UI

Project-specific guidance for `LP.UI`, the WPF user interface. Cross-project rules (build/test commands, solution layout, shared conventions, implementation status) are in the repository root `CLAUDE.md`.

## Targets

SDK-style WPF class library (`UseWPF`), multi-target `net8.0-windows;net48` to match LP.Plugin, `LangVersion 12`, `ImplicitUsings` and `Nullable` enabled; references LP.Core only (never AutoCAD). The same net48 compatibility rules as in `LP.Plugin/AGENTS.md` apply.

## Hosting

`MainWindow` takes an LP.Core `ILightningProtectorRepository`, an `IProtectionAreaRepository` and an `ISettingsStore` (LP.Core `JsonSettingsStore`) and has two hosts:
- **AutoCAD** — the `lightning_protection_ui` command of LP.Plugin shows it modelessly with `AcadLightningProtectorRepository` and `AcadProtectionAreaRepository` (the active drawing), and the settings of the bundle's `defaults.json` (found from the plugin assembly folder) and the user's `%AppData%` file.
- **Standalone** — `LP.UI.App` (`net8.0-windows` `WinExe`) shows it with `InMemoryLightningProtectorRepository` and `InMemoryProtectionAreaRepository` (not connected to a drawing; added and edited protectors stay in memory, picking a position or a protector is not available; an area is calculated with the real LP.Core services, so errors are the same, but only the count of areas per protector or pair is kept). Its settings are the real user file, with `defaults.json` looked up next to the exe (none in a build, so the class defaults apply). Run from `src/Lightning_Protection/`:

  ```bash
  dotnet run --project LP.UI.App/LP.UI.App.csproj
  ```

Every window sets `UseLayoutRounding="True"` (inherited by its content): without it, at a scaled display (e.g. 125 %) an element lands on a fractional device pixel and its 1 px lines, such as the input underline, are smeared over two pixel rows and look thicker than the others. A new window must set it too.

Each window or user control merges `Themes/Styles.xaml` itself: there is no WPF `Application` inside AutoCAD, so nothing may depend on `App` resources. The window refreshes on every activation (the drawing may have changed meanwhile), and a page refreshes when it is selected in the sidebar (another page may have changed the drawing, e.g. a protector edited, deleted or switched inactive, with no activation to report it). A page that changes the drawing in a way other pages show in the sidebar raises `PageViewModel.DrawingChanged`, and `MainViewModel` refreshes every other page at once (the sender keeps its inputs and messages): so far a successful **Build area** (`ProtectionAreaModelViewModel.Built`, passed on by the method page), which updates the Protection areas count.

## Design reference

`design/lightning_protection_ui.html`: the first screen (lightning protectors), the protection areas panel (`zonesPanel()`) and the calculation-method panel (`methodPanel()`; the mock has no SN 4.04.03 entry, so its layout is adapted: the method page holds the model buttons, and the inputs of a model are in its dialog) and the settings panel (`settingsPanel()` and its footer in `footer()`). All user-facing text comes from the resources in Russian or English (see Localization). The window is `ResizeMode="CanMinimize"` (no maximize).

## Folder layout

- `Infrastructure/` — `ObservableObject` (INotifyPropertyChanged), `RelayCommand`, `RelayCommand<T>` (takes the `CommandParameter`, e.g. a grid row), `ValidatableViewModel` (`ObservableObject` with per-property errors through `INotifyDataErrorInfo`: `SetError`, `GetError`, `HasErrors`).
- `Localization/` (`LP.UI.Localization`) — `Localizer` (the UI language: indexer over `Strings`, `SetLanguage`), `LocExtension` (`{loc:Loc Key}` in XAML), `ILanguageSwitcher` (what `MainViewModel` needs of the `Localizer`; a fake in the tests).
- `Resources/` (`LP.UI.Resources`) — `Strings.resx` (English, the neutral language), `Strings.ru-RU.resx` and the generated `Strings.Designer.cs` (see Localization).
- `ViewModels/` (`LP.UI.ViewModels`) — `MainViewModel` (sidebar pages, the settings page apart from them, selected page, source name, refresh, the language change), `PageViewModel` (base for sidebar pages: title, subtitle, icon path with an optional dashed part, section key and caption and whether it shows the caption, refresh); the page view models are grouped by subject in subfolders whose namespaces follow the folders:
  - `ViewModels/LightningProtectors/` (`LP.UI.ViewModels.LightningProtectors`) — `LightningProtectorsPageViewModel`, `LightningProtectorItemViewModel` (grid row), `LightningProtectorDialogViewModel` (add and edit dialog), `DeleteConfirmationViewModel` (delete confirmation).
  - `ViewModels/ProtectionAreas/` (`LP.UI.ViewModels.ProtectionAreas`) — `ProtectionAreasPageViewModel` (the protection areas page) with its rows `ProtectionAreaItemViewModel` and `DeleteAreasConfirmationViewModel` (areas delete confirmation), `CalculationMethodPageViewModel` (the page of a calculation method), `ProtectionAreaModelViewModel` (base of a calculation model's inputs: protector list, hx, reliability, replace, outcome messages, build flow), `ProtectorPairAreaViewModel` (base of a model built from two protectors), `SingleRodAreaViewModel`, `DoubleRodAreaViewModel`, `SingleWireAreaViewModel` and `CombinedAreaViewModel` (single-rod, double-rod, single-wire and combined-rods inputs of a method page) with their selector entries `ProtectorOptionViewModel` and `ReliabilityOptionViewModel` and the check rows `CombinedProtectorItemViewModel`.

  - `ViewModels/Settings/` (`LP.UI.ViewModels.Settings`) — `SettingsPageViewModel` (the settings page; its footer status is LP.Core `SettingsStatus`).

  XAML maps each namespace with its own prefix (`vm` in a view of one subject; `protectors` / `areas` / `settings` next to `vm` in `MainWindow`).
- `Views/` — `LightningProtectorsPage`, `ProtectionAreasPage`, `CalculationMethodPage` and `SettingsPage` (user controls, mapped to their view models by `DataTemplate`s in `MainWindow`), with subfolders:
  - `Views/Dialogs/` (`LP.UI.Views.Dialogs`) — modal windows: `LightningProtectorDialog` (adding and editing), `DeleteConfirmationDialog` (protector delete confirmation), `DeleteAreasConfirmationDialog` (protection areas delete confirmation).
  - `Views/Templates/` — resource dictionaries with one `DataTemplate` each, merged by the view that uses them: `SingleRodAreaTemplate`, `DoubleRodAreaTemplate`, `SingleWireAreaTemplate` and `CombinedAreaTemplate` (the protector inputs of each calculation model, merged by `CalculationMethodPage`). Like the theme files, each merges `Themes/Styles.xaml` itself.
- `Services/` — `IDialogService` (opens modal dialogs: `ShowLightningProtectorDialog`, `ConfirmDelete`, `ConfirmDeleteAreas`; `PickOnDrawing` runs a pick with the window hidden; replaced by a fake in the tests) and its implementation `DialogService` (created by `MainWindow`, which owns the dialogs).
- `Themes/` — resources from the design, split by type. `Styles.xaml` is the single entry point that views merge; it only merges the files below:
  - `Colors.xaml` — palette brushes.
  - `Icons.xaml` — icon geometries (16×16 box; the protection areas icon is `IconZonesMast` plus `IconZonesOutline` drawn dashed), calculation model glyphs (`ModelSingleRodMast` / `ModelSingleRodCone`, `ModelDoubleRodMasts` / `ModelDoubleRodCone`, `ModelSingleWireMasts` / `ModelSingleWireWire` / `ModelSingleWireCone`, `ModelCombinedMasts` / `ModelCombinedCone`, 26×22 box), `AppIcon`, `IconPath` style.
  - `Typography.xaml` — `HintText`, `PageHeader`, `FieldLabel`.
  - `Controls/Buttons.xaml` — `Btn`, `BtnPrimary` (greyed out when disabled, like `Btn`), `BtnDanger` (confirms a destructive action), `BtnDangerOutline` (starts a destructive action confirmed in a dialog), `BtnGhostIcon`, `BtnToggleActive`.
  - `Controls/Inputs.xaml` — `Input`, `UnitInput` (suffix in `Tag`), `Select`, `ProtectorSelectItem` (protector selector item, disabled when the entry is not available), `Check`, `ChoiceOption` (radio button drawn as a bordered box, e.g. reliability), `SegmentOption` (calculation model segment); validation: `FieldErrorTemplate` (default `Validation.ErrorTemplate` of `Input`: red border and the message under the field), `GroupErrorTemplate` (red border only) and `ValidatedFieldMargin`.
  - `Controls/Containers.xaml` — `Card`, `InfoBox`, `ErrorBox`, `PickBadge` (round position number in front of a pair's selector).
  - `Controls/Navigation.xaml` — `NavItem` (sidebar list item), `NavButton` (a radio button drawn as a `NavItem`: the settings entry), `PageTab` (section tab of a page, the settings sections), `NavSectionHeader`.
  - `Controls/DataGrid.xaml` — `GridHeader`, `GridCell`, `GridRow`.

  A `StaticResource` in a merged dictionary does not see its sibling dictionaries, so every file merges the files it references itself (e.g. `Colors.xaml`). Use full `/LP.UI;component/Themes/...` URIs. New resources go to the file of their type, and a new file is added to `Styles.xaml`.

## Lightning protectors page

- Sidebar: **Lightning protectors**, a separator line, **Protection areas** (see below), then a separator line and the **Calculation methods** caption over one page per calculation method (LP.Core `CalculationMethodOption.All`, SN 4.04.03 only so far; see below). Pages are grouped by `PageViewModel.Section`, a key that is never shown (a `PropertyGroupDescription` on the default view of `Pages`, added in `MainWindow.xaml.cs`); the group header `NavSectionHeader` (`Themes/Controls/Navigation.xaml`) draws the separator and the `SectionCaption` of the group's first page, the group without a section has none, and a section whose pages have `HasSectionCaption` false (the protection areas) gets the separator only. **Settings** is at the bottom of the sidebar, under a separator (see Settings page).
- The grid is filled from `ILightningProtectorRepository.GetAll` on every refresh (window activation); the selected row is kept by protector number. A failed load empties the grid and shows its message in the strip under the grid; the next successful load clears it.
- An empty grid shows the empty state over it, as on the protection areas page: the protector icon, "There are no lightning protectors on the drawing." and the hint "Add a lightning protector with the Add button." (`IsEmpty`).
- Columns: Status, No., Name, Title (the description is its tooltip), Type, h, Base, X; Y and the go-to-drawing button. Coordinates show up to 3 decimals (`LightningProtectorItemViewModel.FormatCoordinate`, also used for X / Y in the protector dialog). The type is also its tooltip (always, when set), so a long type cut off with an ellipsis can be read in full. Optional values that are not set show as empty cells. For a protector in paper space, X; Y are paper-space coordinates and an info icon says so (with the layout name).
- The go-to-drawing button (`FocusCommand`, takes the row) selects the row and calls `ILightningProtectorRepository.Focus`; the outcome is shown in the strip under the grid.
- The window is 960 px wide so all columns fit without horizontal scrolling; the grid scrolls vertically with a fixed header.
- Toolbar: Add, then Edit, Delete and the active/inactive switch acting on the selected row. **Add** and **Edit** open the protector dialog, **Delete** the delete confirmation, the switch toggles the active status (all below).

## Protector dialog (add and edit)

- `Views/Dialogs/LightningProtectorDialog` (modal, owned by the main window) with `ViewModels/LightningProtectorDialogViewModel`, opened through `Services/IDialogService.ShowLightningProtectorDialog` (`Services/DialogService`; the tests use a fake). The view model's constructor picks the mode: `(repository, nextNumber)` for add, `(repository, LightningProtectorListEntry)` for edit (`IsEditMode` / `IsAddMode`). The confirm button is `ConfirmCommand` (**Add** or **Save**, `ConfirmText`); the saved protector's data is `Saved`.
- Layout follows the design's "Add lightning protector" modal: Name / Title, Type, Height h (required) / Base height, Position X / Y with **Pick**, Description, the **Active** checkbox and the disabled **Save to database as a template** checkbox (follow-up task).
- Type is optional: the selector starts at **None** (`LightningProtectorDialogViewModel.NoType`, a UI-only entry meaning an empty type), followed by the fixed list of five types (LP.Core `LightningProtectorTypeOption.All`, shared with the `lightning_protector_insert` command). Each entry shows its description as a tooltip. The type name, or an empty value for None, is stored in the `TYPE` attribute.
- The view model (a `ValidatableViewModel`) validates on confirmation (required height in (0; 150] m, numbers accept `.` or `,`, X and Y required in add mode, text lengths from `LightningProtectorBlockService`, also capped by the boxes' `MaxLength`); errors then follow every change.
  - An error of one field is set on its property and shown under that field by `FieldErrorTemplate`. The template draws in the adorner layer and does not take space, so every validated field keeps `ValidatedFieldMargin` free below it.
  - An error shared by several fields (X and Y) is set on each of them, whose boxes use `GroupErrorTemplate` (outline only), and its message goes once to the box at the bottom of the form. That box (`ErrorMessage`) also shows the outcome of a failed save or pick.
- A failed save keeps the dialog open with its message; a successful one closes it, and the page reloads, selects the protector's row and reports it in the strip. Cancel or the close button never saves.

### Add mode

- Valid input goes to `ILightningProtectorRepository.Insert`, which numbers the protector (next free number, shown as a hint) and adds it as active. The **Active** checkbox is disabled and always checked.
- **Pick** closes the dialog (`IsPickRequested`), the dialog service hides the main window, calls `ILightningProtectorRepository.PickPosition` and reopens the dialog with the same view model; a failed pick keeps the entered coordinates and shows the message.

### Edit mode

- **Edit** (selected row) opens the dialog titled "Edit lightning protector — #N Name", filled with the row's current values. The number cannot be changed (hint).
- X / Y show the insertion point but are disabled, and **Pick** is disabled; the hint under them says the position cannot be changed (and names the layout for paper space). The coordinates are not validated or saved.
- The **Active** checkbox is enabled and switches the protector's status.
- **Delete the protection areas built with this lightning protector** (`RemoveProtectionAreas`, edit mode only, unchecked by default): when checked, the save also removes every protection area the protector takes part in, and the strip reports "Lightning protector #N updated. Protection areas deleted: K." (`DeletedAreaCount`; the suffix only when K > 0).
- A stored type that is not in the list (e.g. typed in the `lightning_protector_edit` command) is kept as its own entry after **None**, matched by name ignoring case otherwise, so saving does not lose it.
- Valid input goes to `ILightningProtectorRepository.Update` with the protector's number and the remove-areas choice; only attribute values change, the block is never moved.

## Delete confirmation

- **Delete** (selected row) opens `Views/Dialogs/DeleteConfirmationDialog` (modal, owned by the main window) with `ViewModels/DeleteConfirmationViewModel`, through `IDialogService.ConfirmDelete`. It names the protector ("Delete lightning protector #N Name?"), says that the protection areas built with it are deleted too (`Warning`, a hint like the one under it), and has **Cancel** (default focus, Esc) and a red **Delete** (`BtnDanger`).
- The dialog only confirms and never deletes itself. Cancel, Esc or the close button change nothing (the strip is kept).
- On confirmation the page calls `ILightningProtectorRepository.Delete` with the protector's number, then reloads the list either way (it may be out of date, e.g. the block was erased in the drawing meanwhile) and reports "Lightning protector #N deleted." (followed by " Protection areas deleted: K." when the repository removed any) or the failure message in the strip; a failed reload shows its own message instead.

## Active switch

- The toolbar switch (`ToggleActiveCommand`, `BtnToggleActive`) shows the selected protector's status (`IsSelectedActive`, `ToggleText`) and, on click, calls `ILightningProtectorRepository.ToggleActive` with its number right away — no confirmation. The new status is the opposite of the *stored* one (not of the grid's), so a stale row cannot write the wrong value.
- The page then reloads the list either way (selection kept by number), so the grid, the summary and the switch show the saved status, and reports "Lightning protector #N is now active/inactive." or the failure message in the strip; a failed reload shows its own message instead.

## Protection areas page

- `Views/ProtectionAreasPage` with `ViewModels/ProtectionAreas/ProtectionAreasPageViewModel`; in the sidebar **Protection areas** / "N on the drawing". Layout follows the design's `zonesPanel()`: a card with **Built on the drawing** "N areas" and, while areas are checked, "Selected: k", then the clear button (✕, as in the combined-rods inputs; disabled with nothing checked); the grid; the empty state when there are no areas; the hint under the card; the footer bar with "Selected: k of N" and **Delete selected (k)** (`BtnDangerOutline`, disabled with nothing checked). Deleting areas happens only here.
- Grid columns: a checkbox (the header checkbox `AllChecked` shows all / none / partly checked; a click checks all, or clears all when all were checked), Handle (the label's), Calculation method, Area type (the `[Description]` of `ProtectionAreaKind`, through `EnumHelper.GetDescription`), Reliability, Hx, m, and the lightning protectors `#N (Name), …` (`#N` without a name). The method, the area type and the protectors are trimmed to their columns, with the full text in the tooltip. A click on a row toggles its check (code-behind of the page); checked rows are highlighted, the grid's own selection is not shown.
- The grid is filled from `IProtectionAreaRepository.GetAll` on every refresh; the checks are kept by area id. A failed load empties the grid and shows its message in the strip under the card.
- **Delete selected** opens `Views/Dialogs/DeleteAreasConfirmationDialog` with `DeleteAreasConfirmationViewModel` through `IDialogService.ConfirmDeleteAreas`: laid out as the protector delete dialog: "Delete the selected protection areas from the drawing?" and the hint "Lightning protectors are not deleted. The deletion cannot be undone from this window.", **Cancel** (default focus) and a red **Delete**. The dialog repeats neither the count (the button shows it) nor the list of areas (the checked rows show it). On confirmation the page calls `IProtectionAreaRepository.Delete` with the checked ids, reloads, and reports "Protection areas deleted: N." or the failure message.

## Calculation method page

- `Views/CalculationMethodPage` with `ViewModels/CalculationMethodPageViewModel` (one per `CalculationMethodOption`; in the sidebar the method code as the title and its country and year as the second line, e.g. **SN 4.04.03** / BY · 2020; the page header shows the full name). Layout follows the design's method panel, all in the main window (no modal): a card with the method name and description, the **Calculation model** segment (four columns as in the design: **Single rod** (default), **Double rod**, **Single wire** and **Combined rods**), then the inputs of the selected model; under the card the hint and the outcome boxes; the footer bar holds **Build area**, disabled while the model has no protector to select (none active, or only ones on a layout; `ProtectionAreaModelViewModel.HasProtectorsToSelect`).
- Each model's inputs are a `ProtectionAreaModelViewModel`: `SingleRodAreaViewModel` (`CalculationMethodPageViewModel.SingleRod`), `DoubleRodAreaViewModel` (`DoubleRod`), `SingleWireAreaViewModel` (`SingleWire`) and `CombinedAreaViewModel` (`Combined`). `SelectedModel` (switched by `IsSingleRodSelected` / `IsDoubleRodSelected` / `IsSingleWireSelected` / `IsCombinedSelected`, bound to the segment) is the `DataContext` of the inputs, the build button and the outcome boxes; each model keeps its own inputs and messages. The protector part of the inputs is drawn by a `DataTemplate` per model type (`Views/Templates/`, merged into the page's resources); hx, reliability and replace are shared markup.
- The page's `Refresh` (every window activation) refreshes the selected model, and selecting a model refreshes it: the protector list is reloaded, keeping the selection while the protectors are still available and re-checking the replace checkbox; a failed load shows its message until the next successful one.

## Single-rod inputs

- Fields: **Lightning protector** (selector starting at **None**, followed by the active protectors from `ILightningProtectorRepository.GetAll` as `#N • Name • Type • h = … m` (a name or type that is not set is left out; a protector on a layout ends with `• on a layout`); inactive protectors are left out, and protectors on a layout are listed but cannot be selected; picking an inactive protector on the drawing says it is inactive), the pick button, **Protected height hx** (m, default 0), **Protection reliability Pз** (boxed options from the method's `Reliabilities`, `ChoiceOption` style, default 0.9) and **Replace existing protection areas** (unchecked; enabled only while the selected protector has single-rod areas, from `IProtectionAreaRepository.CountSingleRodAreas`, re-checked after every selection and build).
- Validation on **Build area**, then on every change: a protector is required (None is refused), hx is required, a number (`.` or `,`), not negative and below the protector height (height + base height). LP.Core checks the rest (e.g. hx at or above h0) and its message is shown.
- **Build area** calls `IProtectionAreaRepository.BuildSingleRod` — in AutoCAD the same build as the `lightning_protection_area_single_rod` command. The inputs are kept, so several areas can be built in a row: success shows the repository's outcome text in the info box (no calculated values), a failure shows its message in the error box.
- The pick button runs `IDialogService.PickOnDrawing`, which hides the main window while `ILightningProtectorRepository.PickProtector` runs; the protector list is then reloaded and the picked protector selected. A failed pick, or an unavailable protector, keeps the selection and says why.

## Double-rod inputs

- Layout follows the design's `double` model: **Lightning protector pair** over two rows, each a round position badge (1 / 2, `PickBadge`), a protector selector and a pick button; then hx, reliability and replace as for the single rod.
- Both selectors list the same entries as the single rod (None, active protectors, layout ones disabled), through two filtered views of one list (`FirstProtectors`, `SecondProtectors`, `ListCollectionView`): a protector selected in one position is hidden from the other selector. The setters also refuse the other position's protector, so no path selects one protector twice.
- Each pick button (`PickFirstCommand` / `PickSecondCommand`) picks on the drawing like the single rod; picking the protector already selected in the other position is refused with a message, keeping the selection.
- Validation on **Build area**, then on every change: both protectors are required (and different); hx is required, a number, not negative and below the taller protector's height (the other may have no area at hx). LP.Core checks the rest (e.g. the rods farther apart than Lmax) and its message is shown.
- Replace is enabled only while the pair has double-rod areas (`IProtectionAreaRepository.CountDoubleRodAreas`, counted once both protectors are selected). **Build area** calls `IProtectionAreaRepository.BuildDoubleRod` — in AutoCAD the same build as the `lightning_protection_area_double_rod` command.
- The pair selection (the two filtered views, the setters, the picks with their refusal, the restore on refresh and the validation) is in the base `ProtectorPairAreaViewModel`, shared with the single wire; a model gives the names of its positions and its messages, and may react to a pair change (`OnPairChanged`).

## Single-wire inputs

- Layout follows the design's `cable` model: **Wire suspension points** over two rows with the badges A / B, each a selector and a pick button, then the read-only **Span length** (m); then hx, reliability and replace as for the other models. The design's wire sag is left out: the SN 4.04.03 calculation in LP.Core takes no sag.
- `SingleWireAreaViewModel` derives `ProtectorPairAreaViewModel`, so the selection rules are those of the double rod (a protector chosen for A is hidden from B and refused when picked there, and the reverse). hx must be below the taller support; LP.Core checks the rest.
- `SpanLengthText` is the horizontal distance between the suspension points (`IProtectionAreaRepository.GetSpanLength`, in metres), refreshed on every pair change and reload; "—" while a point is missing or the length cannot be read.
- Replace is enabled only while the wire has single-wire areas (`CountSingleWireAreas`). **Build area** calls `BuildSingleWire` — in AutoCAD the same build as the `lightning_protection_area_single_wire` command.

## Combined-rods inputs

- Layout follows the design's `multi` model: a header row with **Selected lightning protectors (N)** (N counts the checked protectors), **Select on the drawing** and the clear button (✕); a bordered check list (150 px high, scrolls) with a row per protector (`#N`, name and type, `h = … m` on the right), or, with no active protectors, the empty state as on the pages (the protector icon, "There are no active lightning protectors on the drawing." and the hint "Add or activate lightning protectors on the Lightning protectors page.", `IsEmpty`; **Select on the drawing** and the clear button are disabled meanwhile); then hx, reliability and replace as for the other models. The design's warning about inactive protectors is left out: the page's hint under the card already says it.
- The list shows the active protectors from `GetAll`, like the other models' selectors; those on a layout (` — on a layout`) are listed but cannot be checked. The base `Refresh` hands the loaded list to the model through `OnProtectorsLoaded`; the checks of protectors still available are kept.
- **Select on the drawing** runs `IDialogService.PickOnDrawing` with `ILightningProtectorRepository.PickProtectors` (a window selection in AutoCAD). The list is reloaded and the selected protectors are checked in addition to those already checked; selected protectors that cannot be checked (inactive, on a layout, not listed) are named in the error box. The clear button unchecks all.
- Validation on **Build area**, then on every change: at least two protectors checked (the error is drawn under the list); hx is required, a number, not negative and below the lowest checked protector's height. LP.Core checks the rest (e.g. no pair working as a double rod) and its message is shown.
- Replace is enabled only while a combined area of exactly the checked protectors exists (`CountCombinedAreas`, counted once two are checked), as in the command: checking or unchecking a protector makes a new set, so a new area. **Build area** calls `BuildCombined` — in AutoCAD the same build as the `lightning_protection_area_combined` command, with the same outcome text (left-out pairs, unpaired protectors, the built area).

## Settings page

- `Views/SettingsPage` with `ViewModels/Settings/SettingsPageViewModel`; in the sidebar **Settings** / "General" with the gear icon, docked at the bottom of the sidebar under a separator (`MainWindow.xaml`: a `NavButton` bound to `MainViewModel.IsSettingsSelected`). The settings page is `MainViewModel.SettingsPage`, not one of `Pages`: the list's selection is `SelectedNavPage` (null while the settings are selected; the list never clears the selection), and `SelectedPage` may be either.
- Layout follows the design's `settingsPanel()`: the header **Application settings**, the section tabs (`PageTab`; only **General** so far, more sections come with their settings), the **Interface** card with **Interface language** (a `Select` of LP.Core `LanguageOption.All`: exactly Русский and English, each named in its own language), a warning box when the settings could not be read; the footer bar holds **Drop to default** on the left, the status, and **Apply** on the right (no Cancel, as in the design).
- The page edits a draft. `IsDirty` compares it with the saved settings; **Apply** (enabled while dirty) validates the language and saves the draft through `ISettingsStore.Save`. A failed save keeps the saved settings and the active language and shows the reason in the status. A saved change of the language raises `LanguageApplied`.
- **Drop to default** puts the defaults (`ISettingsStore.LoadDefaults`: `defaults.json` over the class defaults) into the draft without saving; **Apply** then writes them to the user file.
- Status (LP.Core `SettingsStatus`, colored in the footer as in the design's `.fst`): idle "Saved in the user profile", unsaved "● There are unsaved changes" (warning), saved "✓ Settings saved" (ok), failed "✕ The settings were not saved. …" (danger).
- Startup: `MainViewModel` creates the settings page (which loads the settings) and sets its language through `ILanguageSwitcher` before it makes the other pages, and `MainWindow` creates the view model before `InitializeComponent`, so every text starts in the saved language. A load warning (unreadable file or unsupported value; the defaults are used) is shown on the settings page.

## Localization

- The UI texts are in `Resources/Strings.resx` (English, the neutral language: `NeutralLanguage` en-US) and `Resources/Strings.ru-RU.resx`, built into the satellite `ru-RU\LP.UI.resources.dll` next to `LP.UI.dll` (the installer stages it). Keys are prefixed by subject (`Common_`, `Protectors_`, `ProtectorDialog_`, `ProtectorType_`, `Areas_`, `AreaKind_`, `DeleteProtector_`, `DeleteAreas_`, `Method_`, `Model_`, `Pair_`, `SingleRod_`, `DoubleRod_`, `SingleWire_`, `Combined_`, `Settings_`, `Main_`). A format text keeps whole sentences with `{0}` placeholders (no concatenated fragments, so each language keeps its own word order), and both languages have the same placeholders (checked by `ResourcesTests`).
- `Strings.Designer.cs` is generated from `Strings.resx` by the `PublicResXFileCodeGenerator` (Visual Studio / Rider, on save) and checked in: a class generated at build time would not be seen by the temporary project that compiles the XAML. A key added to `Strings.resx` needs its property there, and its translation in every `Strings.<language>.resx`.
- XAML: `{loc:Loc Key}` (`xmlns:loc="clr-namespace:LP.UI.Localization"`) binds to `Localizer.Instance[Key]` and follows a language change at once. `AutomationProperties.Name` stays English (the view tests and the UI automation find controls by it).
- C#: `Strings.Key` (its culture is the one set by the `Localizer`). A text a view model computes once is rebuilt by making the pages again: on `LanguageApplied`, `MainViewModel` sets the language, replaces `Pages` with new page view models (their inputs are not kept; the settings page stays selected), refreshes them and re-reads the settings page and the window title.
- The thread cultures are never changed (inside AutoCAD they belong to its process); numbers keep `CultureInfo.InvariantCulture`.
- LP.Core display texts are mapped here, never translated in LP.Core, all through `Localization/DisplayTexts` (a missing resource falls back to the LP.Core text): `ProtectionAreaKind` → `AreaKind_<value>`; `CalculationMethodOption` code, name and description → `Method_<method>_Code` / `_Name` / `_Description` (the sidebar title, the method card, the areas grid; Russian `СН 4.04.03`); the protector types → `ProtectorType_<name without spaces>` and `ProtectorType_<name without spaces>_Description`. The type **names** are drawing data and stay as they are: the dialog shows `LightningProtectorTypeOption.DisplayName` and saves `Name`, the grid and the protector lists show `DisplayTexts.ProtectorType` of the stored text (a known type matched ignoring case, an unknown one as stored). The `OperationResult` messages of LP.Core and LP.Plugin, the window's source name and the AutoCAD command prompts are English (a follow-up task).
- A new language: a `LanguageOption` in LP.Core and a `Strings.<code>.resx` here.

## Tests

`LP.UI.Tests` (`net8.0-windows`, xUnit) tests the view models (`ViewModels/`) and, where the outcome depends on the controls, views rendered in a real window on an STA thread (`Views/`, e.g. the double-rod selectors keeping their shown protectors after a refresh) against the fakes in `Fakes/` (namespace `LP.UI.Tests.Fakes`): `FakeLightningProtectorRepository`, `FakeProtectionAreaRepository`, `FakeDialogService`, `FakeSettingsStore` and `FakeLanguageSwitcher`. The tests check the English texts: `TestCulture` (a module initializer) sets the `Localizer` to en-US once, and no test changes it (the language is shared by the process; `Localization/ResourcesTests` reads the Russian texts through the resource manager instead):

```bash
dotnet test LP.UI.Tests/LP.UI.Tests.csproj
```
