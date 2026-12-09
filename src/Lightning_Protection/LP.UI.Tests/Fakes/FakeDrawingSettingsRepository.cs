using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.UI.Tests.Fakes;

internal class FakeDrawingSettingsRepository : IDrawingSettingsRepository
{
    public List<string> Names { get; set; } = ["1:1", "1:50", "1:100", "1:500"];

    public string Current { get; set; } = "1:100";

    // Set to read no drawing settings, e.g. no drawing is open.
    public string? GetFailure { get; set; }

    // Null makes the scale current.
    public OperationResult<string>? SetResult { get; set; }

    public List<string> SetCalls { get; } = [];

    public OperationResult<DrawingScaleList> GetScales() =>
        GetFailure is not null
            ? OperationResult<DrawingScaleList>.Fail(GetFailure)
            : OperationResult<DrawingScaleList>.Ok(new DrawingScaleList { Names = [.. Names], Current = Current });

    public OperationResult<string> SetCurrentScale(string name)
    {
        SetCalls.Add(name);

        if (SetResult is not null)
            return SetResult;

        Current = name;
        return OperationResult<string>.Ok(name);
    }
}
