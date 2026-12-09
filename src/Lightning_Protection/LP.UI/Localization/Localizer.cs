using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using LP.Core.Models.Settings;
using LP.UI.Resources;

namespace LP.UI.Localization;

// The language of the UI text. Text in XAML binds to the indexer (LocExtension) and follows a change at once; view models read
// Strings, whose culture is set here. The thread cultures are never changed: inside AutoCAD they belong to its process.
public sealed class Localizer : INotifyPropertyChanged, ILanguageSwitcher
{
    public static Localizer Instance { get; } = new();

    private Localizer()
    {
        SetLanguage(LanguageOption.RussianCode);
    }

    public CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

    public string Language => Culture.Name;

    public string this[string key] => Strings.ResourceManager.GetString(key, Culture) ?? key;

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? LanguageChanged;

    public void SetLanguage(string code)
    {
        var option = LanguageOption.Find(code) ?? LanguageOption.Find(LanguageOption.RussianCode)!;
        var culture = CultureInfo.GetCultureInfo(option.Code);

        if (Equals(culture, Culture))
            return;

        Culture = culture;
        Strings.Culture = culture;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
}
