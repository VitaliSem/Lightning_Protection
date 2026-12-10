using System.Globalization;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;

namespace LP.UI.ViewModels.Settings.Tabs;

// The General tab: the interface language of the application settings, and the warning when they could not be read.
public class GeneralSettingsViewModel(Action changed) : ObservableObject
{
    private LanguageOption _selectedLanguage = FindLanguage(null);
    private string _warningMessage = "";

    public IReadOnlyList<LanguageOption> Languages => LanguageOption.All;

    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value is null || !SetProperty(ref _selectedLanguage, value))
                return;

            changed();
        }
    }

    // Settings that could not be read and were replaced by their defaults.
    public string WarningMessage
    {
        get => _warningMessage;
        set
        {
            if (SetProperty(ref _warningMessage, value ?? ""))
                OnPropertyChanged(nameof(HasWarning));
        }
    }

    public bool HasWarning => WarningMessage.Length > 0;

    // Why the draft cannot be saved; null when it can.
    public string? Error => LanguageOption.Find(SelectedLanguage.Code) is null
        ? string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedLanguage, SelectedLanguage.Code)
        : null;

    // Shows saved or default settings without marking a change.
    public void Show(ApplicationSettings settings)
    {
        _selectedLanguage = FindLanguage(settings.Language);
        OnPropertyChanged(nameof(SelectedLanguage));
    }

    public void WriteTo(ApplicationSettings draft) => draft.Language = SelectedLanguage.Code;

    public void OnLanguageChanged() => OnPropertyChanged(string.Empty);

    private static LanguageOption FindLanguage(string? code) =>
        LanguageOption.Find(code) ?? LanguageOption.Find(ApplicationSettings.CreateDefault().Language)!;
}
