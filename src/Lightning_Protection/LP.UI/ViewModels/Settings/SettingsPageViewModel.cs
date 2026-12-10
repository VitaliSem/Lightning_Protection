using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.Settings;

/// <summary>
/// The settings page: edits a draft of the settings, saves it as the user's settings on Apply and puts back the defaults
/// on Drop to default (saved on the next Apply). Changed layer names of the Building tab also rename the drawing layers
/// that hold lightning protectors or protection areas. The Drawing tab edits settings of the active drawing instead: Apply
/// writes them to the drawing, never to the settings files, and they have no defaults (Drop to default leaves them).
/// Apply, Drop to default and the status concern every tab, whichever is selected.
/// </summary>
public class SettingsPageViewModel : PageViewModel
{
    private const double PreviewValue = 1250.4;

    private readonly ISettingsStore _store;
    private readonly IDrawingSettingsRepository _drawingSettings;

    private ApplicationSettings _saved;
    private LanguageOption _selectedLanguage;
    private SettingsStatus _status = SettingsStatus.Idle;
    private string _failureMessage = "";
    private string _warningMessage = "";
    private SettingsTab _selectedTab = SettingsTab.General;
    private string? _savedScale;
    private string? _selectedScale;
    private string? _savedUnits;
    private DrawingUnitOptionViewModel? _selectedUnits;
    private string? _unsupportedUnitsName;
    private int? _savedPrecision;
    private string _precisionText = "";
    private int? _unsupportedPrecision;
    private string? _drawingFailure;

    public SettingsPageViewModel(ISettingsStore store, IDrawingSettingsRepository drawingSettings)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));

        OperationResult<ApplicationSettings> loaded = Load(_store.Load);
        _saved = loaded.Result ?? ApplicationSettings.CreateDefault();
        _selectedLanguage = FindLanguage(_saved.Language);

        ActiveProtectorsLayer = new LayerNameFieldViewModel(BuildingLayer.ActiveProtectors, OnLayerNameChanged);
        InactiveProtectorsLayer = new LayerNameFieldViewModel(BuildingLayer.InactiveProtectors, OnLayerNameChanged);
        ProtectionAreasLayer = new LayerNameFieldViewModel(BuildingLayer.ProtectionAreas, OnLayerNameChanged);
        ProtectionAreaLabelsLayer = new LayerNameFieldViewModel(BuildingLayer.ProtectionAreaLabels, OnLayerNameChanged);
        LayerFields = [ActiveProtectorsLayer, InactiveProtectorsLayer, ProtectionAreasLayer, ProtectionAreaLabelsLayer];
        ShowLayerNames(_saved);

        LoadDrawingSettings();

        ApplyCommand = new RelayCommand(Apply, () => IsDirty && !HasPrecisionError && !HasLayerError);
        DropToDefaultCommand = new RelayCommand(DropToDefault);
        DecreasePrecisionCommand = new RelayCommand(() => StepPrecision(-1), () => HasDrawing);
        IncreasePrecisionCommand = new RelayCommand(() => StepPrecision(1), () => HasDrawing);
    }

    public override string Title => Strings.Settings_Title;

    public override string Subtitle => Strings.Settings_Subtitle;

    public override string IconData =>
        "M5.8,8 A2.2,2.2 0 1 1 10.2,8 A2.2,2.2 0 1 1 5.8,8 M8,1.5 V3.5 M8,12.5 V14.5 M1.5,8 H3.5 M12.5,8 H14.5 " +
        "M3.4,3.4 L4.8,4.8 M11.2,11.2 L12.6,12.6 M12.6,3.4 L11.2,4.8 M4.8,11.2 L3.4,12.6";

    public IReadOnlyList<LanguageOption> Languages => LanguageOption.All;

    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value is null || !SetProperty(ref _selectedLanguage, value))
                return;

            OnDraftChanged();
        }
    }

    // The language of the saved settings, the one the UI shows.
    public string Language => _saved.Language;

    public SettingsTab SelectedTab
    {
        get => _selectedTab;
        set
        {
            if (!SetProperty(ref _selectedTab, value))
                return;

            OnPropertyChanged(nameof(IsGeneralTabSelected));
            OnPropertyChanged(nameof(IsDrawingTabSelected));
            OnPropertyChanged(nameof(IsBuildingTabSelected));
        }
    }

    public bool IsGeneralTabSelected
    {
        get => SelectedTab == SettingsTab.General;
        set
        {
            if (value)
                SelectedTab = SettingsTab.General;
        }
    }

    public bool IsDrawingTabSelected
    {
        get => SelectedTab == SettingsTab.Drawing;
        set
        {
            if (value)
                SelectedTab = SettingsTab.Drawing;
        }
    }

    public bool IsBuildingTabSelected
    {
        get => SelectedTab == SettingsTab.Building;
        set
        {
            if (value)
                SelectedTab = SettingsTab.Building;
        }
    }

    // The layer names of the Building tab, in the order of the tab's grid.
    public LayerNameFieldViewModel ActiveProtectorsLayer { get; }

    public LayerNameFieldViewModel InactiveProtectorsLayer { get; }

    public LayerNameFieldViewModel ProtectionAreasLayer { get; }

    public LayerNameFieldViewModel ProtectionAreaLabelsLayer { get; }

    public IReadOnlyList<LayerNameFieldViewModel> LayerFields { get; }

    public bool HasLayerError => LayerFields.Any(f => f.HasError);

    // The annotation scales of the active drawing, in the drawing's order.
    public ObservableCollection<string> Scales { get; } = [];

    public string? SelectedScale
    {
        get => _selectedScale;
        set
        {
            // The list clears the selection while its scales are replaced.
            if (value is null || !SetProperty(ref _selectedScale, value))
                return;

            OnDraftChanged();
        }
    }

    // The units offered for the drawing: exactly mm, cm and m.
    public IReadOnlyList<DrawingUnitOptionViewModel> Units { get; } =
        DrawingUnitOption.All.Select(u => new DrawingUnitOptionViewModel(u)).ToList();

    // None while the drawing uses a unit that is not offered.
    public DrawingUnitOptionViewModel? SelectedUnits
    {
        get => _selectedUnits;
        set
        {
            // The list clears the selection while the drawing's units are not offered.
            if (value is null || !SetProperty(ref _selectedUnits, value))
                return;

            OnDraftChanged();
        }
    }

    public bool HasUnsupportedUnits => _unsupportedUnitsName is not null;

    public string UnsupportedUnitsWarning => _unsupportedUnitsName is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedUnitsWarning, _unsupportedUnitsName);

    // The decimal places of the drawing's linear units as typed; empty while the drawing's own are not supported.
    public string PrecisionText
    {
        get => _precisionText;
        set
        {
            if (!SetProperty(ref _precisionText, value ?? ""))
                return;

            OnPrecisionChanged();
            OnDraftChanged();
        }
    }

    public bool HasPrecisionError =>
        HasDrawing && !TryGetDraftPrecision(out _) && !(_unsupportedPrecision is not null && _precisionText.Trim().Length == 0);

    public string PrecisionError => HasPrecisionError
        ? string.Format(CultureInfo.InvariantCulture, Strings.Settings_PrecisionInvalid, DrawingPrecision.Min, DrawingPrecision.Max)
        : "";

    public bool HasUnsupportedPrecision => _unsupportedPrecision is not null;

    public string UnsupportedPrecisionWarning => _unsupportedPrecision is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedPrecisionWarning,
            _unsupportedPrecision, DrawingPrecision.Min, DrawingPrecision.Max);

    // A sample coordinate with the typed precision, or the drawing's own while the typed one is not valid.
    public string PrecisionPreview => string.Format(CultureInfo.InvariantCulture, Strings.Settings_PrecisionPreview,
        LightningProtectorItemViewModel.FormatCoordinate(PreviewValue,
            TryGetDraftPrecision(out var precision) ? precision : _savedPrecision ?? DrawingPrecision.Max));

    public bool HasDrawing => _savedScale is not null;

    // Why the drawing settings could not be read, e.g. no drawing is open.
    public string DrawingWarningMessage => _drawingFailure is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_DrawingLoadWarning, _drawingFailure);

    public bool HasDrawingWarning => _drawingFailure is not null;

    // Unsaved changes on any tab, not only the selected one.
    public bool IsDirty => IsApplicationDirty || IsDrawingDirty;

    public SettingsStatus Status
    {
        get => _status;
        private set
        {
            if (SetProperty(ref _status, value))
                OnPropertyChanged(nameof(StatusText));
        }
    }

    public string StatusText => Status switch
    {
        SettingsStatus.Unsaved => Strings.Settings_StatusUnsaved,
        SettingsStatus.Saved => Strings.Settings_StatusSaved,
        SettingsStatus.Failed => string.Format(CultureInfo.InvariantCulture, Strings.Settings_StatusFailed, _failureMessage),
        _ => Strings.Settings_StatusIdle,
    };

    // Settings that could not be read and were replaced by their defaults.
    public string WarningMessage
    {
        get => _warningMessage;
        private set
        {
            if (SetProperty(ref _warningMessage, value))
                OnPropertyChanged(nameof(HasWarning));
        }
    }

    public bool HasWarning => WarningMessage.Length > 0;

    public ICommand ApplyCommand { get; }

    public ICommand DropToDefaultCommand { get; }

    public ICommand DecreasePrecisionCommand { get; }

    public ICommand IncreasePrecisionCommand { get; }

    // Raised after a saved change of the language.
    public event EventHandler? LanguageApplied;

    // The active drawing may have been switched or its scale or units changed in AutoCAD.
    public override void Refresh() => LoadDrawingSettings();

    // The language has changed: every text of the page is read again.
    public void OnLanguageChanged()
    {
        foreach (var units in Units)
            units.OnLanguageChanged();

        ValidateLayerNames();
        OnPropertyChanged(string.Empty);
    }

    private ApplicationSettings Draft => new()
    {
        Language = SelectedLanguage.Code,
        ActiveProtectorsLayer = ActiveProtectorsLayer.Name,
        InactiveProtectorsLayer = InactiveProtectorsLayer.Name,
        ProtectionAreasLayer = ProtectionAreasLayer.Name,
        ProtectionAreaLabelsLayer = ProtectionAreaLabelsLayer.Name,
    };

    // The settings saved in the user's settings file: the General and Building tabs.
    private bool IsApplicationDirty => !Draft.Equals(_saved);

    private bool IsDrawingDirty => IsScaleDirty || IsUnitsDirty || IsPrecisionDirty;

    private bool IsScaleDirty => HasDrawing && !string.Equals(SelectedScale, _savedScale, StringComparison.Ordinal);

    private bool IsUnitsDirty =>
        HasDrawing && SelectedUnits is not null && !string.Equals(SelectedUnits.Code, _savedUnits, StringComparison.Ordinal);

    private bool IsPrecisionDirty => HasDrawing && TryGetDraftPrecision(out var precision) && precision != _savedPrecision;

    /// <summary>
    /// Saves the changed application settings and writes the changed drawing settings to the drawing; a failure keeps
    /// what is not applied yet as the draft.
    /// </summary>
    private void Apply()
    {
        if (HasPrecisionError || HasLayerError)
            return;

        var languageChanged = false;

        if (IsApplicationDirty && !ApplyApplication(out languageChanged))
            return;

        if (IsDrawingDirty && !ApplyDrawing())
            return;

        OnPropertyChanged(nameof(IsDirty));
        Status = SettingsStatus.Saved;

        if (languageChanged)
            LanguageApplied?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Renames the drawing layers of the changed layer names, then saves the settings; when the save fails the layers
    /// are renamed back, so the drawing and the settings stay in step. A failure keeps the saved settings and the
    /// active language.
    /// </summary>
    private bool ApplyApplication(out bool languageChanged)
    {
        languageChanged = false;

        if (LanguageOption.Find(SelectedLanguage.Code) is null)
        {
            Fail(string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedLanguage, SelectedLanguage.Code));
            return false;
        }

        ApplicationSettings draft = Draft;

        var renames = LayerFields
            .Select(f => new LayerRename { Layer = f.Layer, OldName = _saved.GetLayer(f.Layer), NewName = f.Name })
            .Where(r => !string.Equals(r.OldName, r.NewName, StringComparison.Ordinal))
            .ToList();

        OperationResult<IReadOnlyList<LayerRename>>? renamed = null;

        if (renames.Count > 0)
        {
            renamed = _drawingSettings.RenameLayers(renames);

            if (!renamed.IsSuccess)
            {
                Fail(string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerRenameFailed, renamed.Message ?? ""));
                return false;
            }
        }

        OperationResult<ApplicationSettings> saved = _store.Save(draft);

        if (!saved.IsSuccess || saved.Result is null)
        {
            Fail(RenameBack(renamed?.Result, saved.Message ?? ""));
            return false;
        }

        languageChanged = !string.Equals(saved.Result.Language, _saved.Language, StringComparison.OrdinalIgnoreCase);

        _saved = saved.Result;
        _selectedLanguage = FindLanguage(_saved.Language);
        ShowLayerNames(_saved);
        OnPropertyChanged(nameof(SelectedLanguage));
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(IsDirty));

        return true;
    }

    // Undoes the renames of a failed apply; returns the failure message, extended when the layers stay renamed.
    private string RenameBack(IReadOnlyList<LayerRename>? renamed, string message)
    {
        if (renamed is null || renamed.Count == 0)
            return message;

        OperationResult<IReadOnlyList<LayerRename>> back = _drawingSettings.RenameLayers(renamed.Select(r => r.Reverse()).ToList());

        return back.IsSuccess
            ? message
            : string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerRenameBackFailed, message, back.Message ?? "");
    }

    // A change that is set stays set when the next one fails.
    private bool ApplyDrawing()
    {
        if (IsScaleDirty)
        {
            OperationResult<string> set = _drawingSettings.SetCurrentScale(SelectedScale!);

            if (!set.IsSuccess)
            {
                Fail(set.Message ?? "");
                return false;
            }

            _savedScale = SelectedScale;
            OnPropertyChanged(nameof(IsDirty));
        }

        if (IsUnitsDirty)
        {
            OperationResult<string> set = _drawingSettings.SetUnits(SelectedUnits!.Code);

            if (!set.IsSuccess)
            {
                Fail(set.Message ?? "");
                return false;
            }

            _savedUnits = SelectedUnits.Code;
            _unsupportedUnitsName = null;
            OnPropertyChanged(nameof(HasUnsupportedUnits));
            OnPropertyChanged(nameof(UnsupportedUnitsWarning));
            OnPropertyChanged(nameof(IsDirty));
        }

        if (IsPrecisionDirty && TryGetDraftPrecision(out var precision))
        {
            OperationResult<int> set = _drawingSettings.SetPrecision(precision);

            if (!set.IsSuccess)
            {
                Fail(set.Message ?? "");
                return false;
            }

            _savedPrecision = set.Result;
            _unsupportedPrecision = null;
            OnPrecisionChanged();
            OnPropertyChanged(nameof(IsDirty));
        }

        return true;
    }

    /// <summary>
    /// Reads the scales, units and precision of the active drawing. An unsaved scale stays selected while the drawing still
    /// has it and an unsaved unit and precision stay, otherwise the drawing's own are selected; units that are not offered
    /// select none and a precision out of the supported range leaves the field empty.
    /// </summary>
    private void LoadDrawingSettings()
    {
        var draftScale = IsScaleDirty ? _selectedScale : null;
        var draftUnits = IsUnitsDirty ? _selectedUnits : null;
        var draftPrecision = IsPrecisionDirty ? _precisionText : null;
        var scales = _drawingSettings.GetScales();
        var units = scales.IsSuccess && scales.Result is not null ? _drawingSettings.GetUnits() : null;
        var precision = units is not null && units.IsSuccess && units.Result is not null ? _drawingSettings.GetPrecision() : null;

        if (!scales.IsSuccess || scales.Result is null || units is null || !units.IsSuccess || units.Result is null
            || precision is null || !precision.IsSuccess)
        {
            Scales.Clear();
            _savedScale = null;
            _selectedScale = null;
            _savedUnits = null;
            _selectedUnits = null;
            _unsupportedUnitsName = null;
            _savedPrecision = null;
            _precisionText = "";
            _unsupportedPrecision = null;
            _drawingFailure = (units is null ? scales.Message : precision is null ? units.Message : precision.Message) ?? "";
        }
        else
        {
            if (!Scales.SequenceEqual(scales.Result.Names))
            {
                Scales.Clear();

                foreach (var name in scales.Result.Names)
                    Scales.Add(name);
            }

            _savedScale = scales.Result.Current;
            _selectedScale = draftScale is not null && Scales.Contains(draftScale) ? draftScale : _savedScale;

            var savedUnits = Units.FirstOrDefault(u => string.Equals(u.Code, units.Result.Current, StringComparison.OrdinalIgnoreCase));
            _savedUnits = savedUnits?.Code;
            _selectedUnits = draftUnits ?? savedUnits;
            _unsupportedUnitsName = savedUnits is null ? units.Result.Name ?? "" : null;

            var isPrecisionSupported = DrawingPrecision.IsSupported(precision.Result);
            _savedPrecision = isPrecisionSupported ? precision.Result : null;
            _unsupportedPrecision = isPrecisionSupported ? null : precision.Result;
            _precisionText = draftPrecision ?? _savedPrecision?.ToString(CultureInfo.InvariantCulture) ?? "";
            _drawingFailure = null;
        }

        OnPropertyChanged(nameof(SelectedScale));
        OnPropertyChanged(nameof(SelectedUnits));
        OnPropertyChanged(nameof(HasUnsupportedUnits));
        OnPropertyChanged(nameof(UnsupportedUnitsWarning));
        OnPropertyChanged(nameof(PrecisionText));
        OnPrecisionChanged();
        OnPropertyChanged(nameof(HasDrawing));
        OnPropertyChanged(nameof(DrawingWarningMessage));
        OnPropertyChanged(nameof(HasDrawingWarning));
        OnPropertyChanged(nameof(IsDirty));

        if (Status == SettingsStatus.Unsaved && !IsDirty)
            Status = SettingsStatus.Idle;
    }

    private void DropToDefault()
    {
        OperationResult<ApplicationSettings> defaults = Load(_store.LoadDefaults);
        ApplicationSettings settings = defaults.Result ?? ApplicationSettings.CreateDefault();

        SelectedLanguage = FindLanguage(settings.Language);
        ShowLayerNames(settings);
        OnDraftChanged();
    }

    private void ShowLayerNames(ApplicationSettings settings)
    {
        foreach (var field in LayerFields)
            field.Reset(settings.GetLayer(field.Layer));

        ValidateLayerNames();
    }

    private void OnLayerNameChanged()
    {
        ValidateLayerNames();
        OnDraftChanged();
    }

    // Each name must be a valid layer name of its own, not used by another layer.
    private void ValidateLayerNames()
    {
        var duplicates = LayerNameHelper.FindDuplicates(LayerFields.ToDictionary(f => f.Layer, f => f.Name));

        foreach (var field in LayerFields)
        {
            var error = LayerNameHelper.Check(field.Name);

            field.Error = error != LayerNameError.None
                ? DescribeLayerNameError(error, field.Name)
                : duplicates.Contains(field.Layer) ? Strings.Settings_LayerNameDuplicate : "";
        }

        OnPropertyChanged(nameof(HasLayerError));
    }

    private static string DescribeLayerNameError(LayerNameError error, string name) => error switch
    {
        LayerNameError.Empty => Strings.Settings_LayerNameEmpty,
        LayerNameError.EdgeSpaces => Strings.Settings_LayerNameSpaces,
        LayerNameError.TooLong => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameTooLong, LayerConstants.MaxNameLength),
        LayerNameError.InvalidCharacters => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameInvalid,
            LayerConstants.InvalidNameCharacters),
        LayerNameError.Reserved => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameReserved, name),
        _ => "",
    };

    // Steps from the typed precision, or from the drawing's unsupported one, and keeps the result in the supported range.
    private void StepPrecision(int step)
    {
        var current = int.TryParse(_precisionText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var typed)
            ? typed
            : _unsupportedPrecision ?? DrawingPrecision.Min;

        var next = Math.Min(Math.Max(current + step, DrawingPrecision.Min), DrawingPrecision.Max);
        PrecisionText = next.ToString(CultureInfo.InvariantCulture);
    }

    private bool TryGetDraftPrecision(out int precision) =>
        int.TryParse(_precisionText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out precision)
        && DrawingPrecision.IsSupported(precision);

    private void OnPrecisionChanged()
    {
        OnPropertyChanged(nameof(HasPrecisionError));
        OnPropertyChanged(nameof(PrecisionError));
        OnPropertyChanged(nameof(HasUnsupportedPrecision));
        OnPropertyChanged(nameof(UnsupportedPrecisionWarning));
        OnPropertyChanged(nameof(PrecisionPreview));
    }

    private void OnDraftChanged()
    {
        OnPropertyChanged(nameof(IsDirty));
        Status = IsDirty ? SettingsStatus.Unsaved : SettingsStatus.Idle;
    }

    private void Fail(string message)
    {
        _failureMessage = message;
        Status = SettingsStatus.Failed;
        OnPropertyChanged(nameof(StatusText));
    }

    private OperationResult<ApplicationSettings> Load(Func<OperationResult<ApplicationSettings>> load)
    {
        OperationResult<ApplicationSettings> loaded = load();

        if (!loaded.IsSuccess || loaded.Result is null)
        {
            WarningMessage = string.Format(CultureInfo.InvariantCulture, Strings.Settings_LoadWarning, loaded.Message ?? "");
            return OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault());
        }

        WarningMessage = string.IsNullOrEmpty(loaded.Message)
            ? ""
            : string.Format(CultureInfo.InvariantCulture, Strings.Settings_LoadWarning, loaded.Message);

        return loaded;
    }

    private static LanguageOption FindLanguage(string? code) =>
        LanguageOption.Find(code) ?? LanguageOption.Find(ApplicationSettings.CreateDefault().Language)!;
}
