using LP.UI.Localization;

namespace LP.UI.Tests.Fakes;

// Records the languages set; the UI text of the tests stays in English (TestCulture).
internal class FakeLanguageSwitcher : ILanguageSwitcher
{
    public string Language { get; private set; } = "";

    public List<string> Set { get; } = [];

    public void SetLanguage(string code)
    {
        Language = code;
        Set.Add(code);
    }
}
