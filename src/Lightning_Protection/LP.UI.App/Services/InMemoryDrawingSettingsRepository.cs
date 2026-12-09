using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.UI.App.Services;

// Drawing settings without a drawing: a sample scale list whose current scale is kept in memory.
public class InMemoryDrawingSettingsRepository : IDrawingSettingsRepository
{
    private readonly List<string> _scales = ["1:1", "1:50", "1:100", "1:200", "1:500"];
    private string _current = "1:100";

    public OperationResult<DrawingScaleList> GetScales() =>
        OperationResult<DrawingScaleList>.Ok(new DrawingScaleList { Names = [.. _scales], Current = _current });

    public OperationResult<string> SetCurrentScale(string name)
    {
        if (!_scales.Contains(name))
            return OperationResult<string>.Fail($"The drawing has no scale \"{name}\".");

        _current = name;
        return OperationResult<string>.Ok(name);
    }
}
