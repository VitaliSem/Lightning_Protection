namespace LP.Plugin.Models;

public class KeywordPromptDto
{
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<string> Keywords { get; set; } = [];
    public string? DefaultKeyword { get; set; }
}
