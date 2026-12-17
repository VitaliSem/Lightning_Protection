using System.Globalization;
using System.Windows.Input;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;
using LP.UI.ViewModels.Settings.Tabs;

namespace LP.UI.ViewModels.Settings;

/// <summary>
/// The settings page: the tab strip, Apply, Drop to default and the status, shared by every tab; each tab has its own
/// view model. The General, Database and Building tabs edit one draft of the application settings, saved as the user's settings
/// on Apply (changed layer names first rename the drawing layers) and reset to the defaults on Drop to default (saved
/// on the next Apply). The Drawing tab edits settings of the active drawing instead: Apply writes them to the drawing,
/// never to the settings files, and they have no defaults (Drop to default leaves them).
/// </summary>
public class SettingsPageViewModel : PageViewModel
{
    private readonly ISettingsStore _store;

    private ApplicationSettings _saved;
    private SettingsStatus _status = SettingsStatus.Idle;
    private string _failureMessage = "";
    private SettingsTab _selectedTab = SettingsTab.General;

    public SettingsPageViewModel(ISettingsStore store, IDrawingSettingsRepository drawingSettings, IDialogService dialogService,
        IDatabaseConnection database, ILightningProtectorRecordRepositoryFactory records)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));

        General = new GeneralSettingsViewModel(OnDraftChanged);
        Drawing = new DrawingSettingsViewModel(drawingSettings, OnDraftChanged);
        Database = new DatabaseSettingsViewModel(dialogService, database, records, OnDraftChanged);
        Building = new BuildingSettingsViewModel(drawingSettings, dialogService, OnDraftChanged);

        _saved = Load(_store.Load).Result ?? ApplicationSettings.CreateDefault();
        General.Show(_saved);
        Database.Show(_saved, _saved);
        Building.Show(_saved);
        Drawing.Load();

        ApplyCommand = new RelayCommand(Apply, () => IsDirty && !HasError);
        DropToDefaultCommand = new RelayCommand(DropToDefault);
    }

    public override string Title => Strings.Settings_Title;

    public override string Subtitle => Strings.Settings_Subtitle;

    public override string IconData =>
        "M5.8,8 A2.2,2.2 0 1 1 10.2,8 A2.2,2.2 0 1 1 5.8,8 M8,1.5 V3.5 M8,12.5 V14.5 M1.5,8 H3.5 M12.5,8 H14.5 " +
        "M3.4,3.4 L4.8,4.8 M11.2,11.2 L12.6,12.6 M12.6,3.4 L11.2,4.8 M4.8,11.2 L3.4,12.6";

    public GeneralSettingsViewModel General { get; }

    public DrawingSettingsViewModel Drawing { get; }

    public DatabaseSettingsViewModel Database { get; }

    public BuildingSettingsViewModel Building { get; }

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
            OnPropertyChanged(nameof(IsDatabaseTabSelected));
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

    public bool IsDatabaseTabSelected
    {
        get => SelectedTab == SettingsTab.Database;
        set
        {
            if (value)
                SelectedTab = SettingsTab.Database;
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

    // Unsaved changes on any tab, not only the selected one.
    public bool IsDirty => IsApplicationDirty || Drawing.IsDirty;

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

    public ICommand ApplyCommand { get; }

    public ICommand DropToDefaultCommand { get; }

    // Raised after a saved change of the language.
    public event EventHandler? LanguageApplied;

    // Raised after every Apply, also a failed one: a part of the settings may already be saved or written to the drawing.
    public event EventHandler? Applied;

    // The active drawing may have been switched or its scale or units changed in AutoCAD.
    public override void Refresh()
    {
        Drawing.Load();
        Database.Refresh();
        OnPropertyChanged(nameof(IsDirty));

        if (Status == SettingsStatus.Unsaved && !IsDirty)
            Status = SettingsStatus.Idle;
    }

    // The language has changed: every text of the page and its tabs is read again.
    public void OnLanguageChanged()
    {
        General.OnLanguageChanged();
        Drawing.OnLanguageChanged();
        Database.OnLanguageChanged();
        Building.OnLanguageChanged();
        OnPropertyChanged(string.Empty);
    }

    // The application settings of the General, Database and Building tabs.
    private ApplicationSettings Draft
    {
        get
        {
            var draft = new ApplicationSettings();

            General.WriteTo(draft);
            Database.WriteTo(draft);
            Building.WriteTo(draft);

            return draft;
        }
    }

    // A value of some tab that cannot be applied.
    private bool HasError => Drawing.HasPrecisionError || Database.HasDatabaseError || Building.HasError;

    private bool IsApplicationDirty => !Draft.Equals(_saved);

    /// <summary>
    /// Saves the changed application settings and writes the changed drawing settings to the drawing; a failure keeps
    /// what is not applied yet as the draft.
    /// </summary>
    private void Apply()
    {
        if (HasError)
            return;

        ApplyChanges();
        Applied?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyChanges()
    {
        var languageChanged = false;

        if (IsApplicationDirty && !ApplyApplication(out languageChanged))
            return;

        if (Drawing.IsDirty)
        {
            OperationResult<bool> applied = Drawing.Apply();
            OnPropertyChanged(nameof(IsDirty));

            if (!applied.IsSuccess)
            {
                Fail(applied.Message ?? "");
                return;
            }
        }

        OnPropertyChanged(nameof(IsDirty));
        Status = SettingsStatus.Saved;

        if (languageChanged)
            LanguageApplied?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Renames the layers, changes the protector block and saves the settings, undoing the earlier steps on a failure.</summary>
    private bool ApplyApplication(out bool languageChanged)
    {
        languageChanged = false;

        if (General.Error is { } error)
        {
            Fail(error);
            return false;
        }

        ApplicationSettings draft = Draft;
        OperationResult<IReadOnlyList<LayerRename>> renamed = Building.RenameLayers(_saved);

        if (!renamed.IsSuccess)
        {
            Fail(renamed.Message ?? "");
            return false;
        }

        OperationResult<ProtectorBlockChange?> blockChanged = Building.Block.ChangeDrawingBlock(_saved);

        if (!blockChanged.IsSuccess)
        {
            Fail(Building.RenameBack(renamed.Result ?? [], blockChanged.Message ?? ""));
            return false;
        }

        OperationResult<ApplicationSettings> saved = _store.Save(draft);

        if (!saved.IsSuccess || saved.Result is null)
        {
            var message = Building.Block.ChangeDrawingBlockBack(blockChanged.Result, saved.Message ?? "");
            Fail(Building.RenameBack(renamed.Result ?? [], message));
            return false;
        }

        languageChanged = !string.Equals(saved.Result.Language, _saved.Language, StringComparison.OrdinalIgnoreCase);

        _saved = saved.Result;
        General.Show(_saved);
        Database.Show(_saved, _saved);
        Building.Show(_saved);
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(IsDirty));

        return true;
    }

    private void DropToDefault()
    {
        ApplicationSettings defaults = Load(_store.LoadDefaults).Result ?? ApplicationSettings.CreateDefault();

        General.Show(defaults);
        Database.Show(defaults, _saved);
        Building.Show(defaults);
        Building.Block.ClearDrawing();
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

    // Loads the application settings; what could not be read is reported on the General tab and replaced by defaults.
    private OperationResult<ApplicationSettings> Load(Func<OperationResult<ApplicationSettings>> load)
    {
        OperationResult<ApplicationSettings> loaded = load();

        if (!loaded.IsSuccess || loaded.Result is null)
        {
            General.WarningMessage = string.Format(CultureInfo.InvariantCulture, Strings.Settings_LoadWarning, loaded.Message ?? "");
            return OperationResult<ApplicationSettings>.Ok(ApplicationSettings.CreateDefault());
        }

        General.WarningMessage = string.IsNullOrEmpty(loaded.Message)
            ? ""
            : string.Format(CultureInfo.InvariantCulture, Strings.Settings_LoadWarning, loaded.Message);

        return loaded;
    }
}
