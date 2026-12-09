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
/// on Drop to default (saved on the next Apply).
/// </summary>
public class SettingsPageViewModel : PageViewModel
{
    private readonly ISettingsStore _store;

    private ApplicationSettings _saved;
    private LanguageOption _selectedLanguage;
    private SettingsStatus _status = SettingsStatus.Idle;
    private string _failureMessage = "";
    private string _warningMessage = "";

    public SettingsPageViewModel(ISettingsStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));

        OperationResult<ApplicationSettings> loaded = Load(_store.Load);
        _saved = loaded.Result ?? ApplicationSettings.CreateDefault();
        _selectedLanguage = FindLanguage(_saved.Language);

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

    public bool IsDirty => !Draft.Equals(_saved);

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

    public override void Refresh()
    {
    }

    // The language has changed: every text of the page is read again.
    public void OnLanguageChanged() => OnPropertyChanged(string.Empty);

    private ApplicationSettings Draft => new() { Language = SelectedLanguage.Code };

    /// <summary>Validates and saves the draft; a failed save keeps the saved settings and the active language.</summary>
    private void Apply()
    {
        if (LanguageOption.Find(SelectedLanguage.Code) is null)
        {
            Fail(string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedLanguage, SelectedLanguage.Code));
            return;
        }

        OperationResult<ApplicationSettings> saved = _store.Save(Draft);

        if (!saved.IsSuccess || saved.Result is null)
        {
            Fail(saved.Message ?? "");
            return;
        }

        var languageChanged = !string.Equals(saved.Result.Language, _saved.Language, StringComparison.OrdinalIgnoreCase);

        _saved = saved.Result;
        _selectedLanguage = FindLanguage(_saved.Language);
        OnPropertyChanged(nameof(SelectedLanguage));
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(IsDirty));
        Status = SettingsStatus.Saved;

        if (languageChanged)
            LanguageApplied?.Invoke(this, EventArgs.Empty);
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
