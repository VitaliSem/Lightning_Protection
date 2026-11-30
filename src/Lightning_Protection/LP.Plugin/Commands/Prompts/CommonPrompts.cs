using LP.Plugin.Models;

namespace LP.Plugin.Commands.Prompts;

public static class CommonPrompts
{
    private const string YesKeyword = "Yes";
    private const string NoKeyword = "No";

    public static KeywordPromptDto YesNoPrompt(string label, bool defaultValue) =>
        KeywordPrompt(label, [YesKeyword, NoKeyword], defaultValue ? YesKeyword : NoKeyword);

    public static bool IsYes(string? keyword) => string.Equals(keyword, YesKeyword, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Builds a keyword prompt whose message lists the keywords and the default shown in angle brackets;
    /// without a default keyword an empty input chooses none.
    /// </summary>
    public static KeywordPromptDto KeywordPrompt(string label, IReadOnlyList<string> keywords, string? defaultKeyword = null) => new()
    {
        Message = label + " [" + string.Join("/", keywords) + "] <" + (defaultKeyword ?? "none") + ">: ",
        Keywords = keywords,
        DefaultKeyword = defaultKeyword,
    };
}
