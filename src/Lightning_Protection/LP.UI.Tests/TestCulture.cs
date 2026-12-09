using System.Runtime.CompilerServices;
using LP.UI.Localization;

namespace LP.UI.Tests;

internal static class TestCulture
{
    // The tests check the English texts; the language is shared by the process, so it is set once and never changed.
    [ModuleInitializer]
    internal static void UseEnglish() => Localizer.Instance.SetLanguage("en-US");
}
