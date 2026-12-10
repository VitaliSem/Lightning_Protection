using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;

namespace LP.UI.ViewModels.Settings;

/// <summary>
/// The settings page: edits a draft of the settings, saves it as the user's settings on Apply and puts back the defaults
/// on Drop to default (saved on the next Apply). The Drawing tab edits settings of the active drawing instead: Apply
/// writes them to the drawing, never to the settings files, and they have no defaults (Drop to default leaves them).
/// Apply, Drop to default and the status concern every tab, whichever is selected.
/// </summary>
public class SettingsPageViewModel : PageViewModel
{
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
    private string? _drawingFailure;

    public SettingsPageViewModel(ISettingsStore store, IDrawingSettingsRepository drawingSettings)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));

        OperationResult<ApplicationSettings> loaded = Load(_store.Load);
        _saved = loaded.Result ?? ApplicationSettings.CreateDefault();
        _selectedLanguage = FindLanguage(_saved.Language);

        LoadDrawingSettings();

        ApplyCommand = new RelayCommand(Apply, () => IsDirty);
        DropToDefaultCommand = new RelayCommand(DropToDefault);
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

    public bool HasDrawing => _savedScale is not null;

    // Why the drawing settings could not be read, e.g. no drawing is open.
    public string DrawingWarningMessage => _drawingFailure is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_DrawingLoadWarning, _drawingFailure);

    public bool HasDrawingWarning => _drawingFailure is not null;

    // Unsaved changes on any tab, not only the selected one.
    public bool IsDirty => IsGeneralDirty || IsDrawingDirty;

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

    // Raised after a saved change of the language.
    public event EventHandler? LanguageApplied;

    // The active drawing may have been switched or its scale or units changed in AutoCAD.
    public override void Refresh() => LoadDrawingSettings();

    // The language has changed: every text of the page is read again.
    public void OnLanguageChanged()
    {
        foreach (var units in Units)
            units.OnLanguageChanged();

        OnPropertyChanged(string.Empty);
    }

    private ApplicationSettings Draft => new() { Language = SelectedLanguage.Code };

    private bool IsGeneralDirty => !Draft.Equals(_saved);

    private bool IsDrawingDirty => IsScaleDirty || IsUnitsDirty;

    private bool IsScaleDirty => HasDrawing && !string.Equals(SelectedScale, _savedScale, StringComparison.Ordinal);

    private bool IsUnitsDirty =>
        HasDrawing && SelectedUnits is not null && !string.Equals(SelectedUnits.Code, _savedUnits, StringComparison.Ordinal);

    /// <summary>
    /// Saves the changed application settings and writes the changed drawing settings to the drawing; a failure keeps
    /// what is not applied yet as the draft.
    /// </summary>
    private void Apply()
    {
        var languageChanged = false;

        if (IsGeneralDirty && !ApplyGeneral(out languageChanged))
            return;

        if (IsDrawingDirty && !ApplyDrawing())
            return;

        OnPropertyChanged(nameof(IsDirty));
        Status = SettingsStatus.Saved;

        if (languageChanged)
            LanguageApplied?.Invoke(this, EventArgs.Empty);
    }

    // A failed save keeps the saved settings and the active language.
    private bool ApplyGeneral(out bool languageChanged)
    {
        languageChanged = false;

        if (LanguageOption.Find(SelectedLanguage.Code) is null)
        {
            Fail(string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedLanguage, SelectedLanguage.Code));
            return false;
        }

        OperationResult<ApplicationSettings> saved = _store.Save(Draft);

        if (!saved.IsSuccess || saved.Result is null)
        {
            Fail(saved.Message ?? "");
            return false;
        }

        languageChanged = !string.Equals(saved.Result.Language, _saved.Language, StringComparison.OrdinalIgnoreCase);

        _saved = saved.Result;
        _selectedLanguage = FindLanguage(_saved.Language);
        OnPropertyChanged(nameof(SelectedLanguage));
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(IsDirty));

        return true;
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

        return true;
    }

    /// <summary>
    /// Reads the scales and units of the active drawing. An unsaved scale stays selected while the drawing still has it and
    /// an unsaved unit stays selected, otherwise the drawing's own are selected; units that are not offered select none.
    /// </summary>
    private void LoadDrawingSettings()
    {
        var draftScale = IsScaleDirty ? _selectedScale : null;
        var draftUnits = IsUnitsDirty ? _selectedUnits : null;
        var scales = _drawingSettings.GetScales();
        var units = scales.IsSuccess && scales.Result is not null ? _drawingSettings.GetUnits() : null;

        if (!scales.IsSuccess || scales.Result is null || units is null || !units.IsSuccess || units.Result is null)
        {
            Scales.Clear();
            _savedScale = null;
            _selectedScale = null;
            _savedUnits = null;
            _selectedUnits = null;
            _unsupportedUnitsName = null;
            _drawingFailure = (units is null ? scales.Message : units.Message) ?? "";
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
            _drawingFailure = null;
        }

        OnPropertyChanged(nameof(SelectedScale));
        OnPropertyChanged(nameof(SelectedUnits));
        OnPropertyChanged(nameof(HasUnsupportedUnits));
        OnPropertyChanged(nameof(UnsupportedUnitsWarning));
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

        SelectedLanguage = FindLanguage((defaults.Result ?? ApplicationSettings.CreateDefault()).Language);
        OnDraftChanged();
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
