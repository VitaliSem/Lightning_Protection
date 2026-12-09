namespace LP.UI.Localization;

// Switches the language of the UI text; Localizer in the window, a fake in the tests (the language is shared by the process).
public interface ILanguageSwitcher
{
    string Language { get; }

    void SetLanguage(string code);
}
