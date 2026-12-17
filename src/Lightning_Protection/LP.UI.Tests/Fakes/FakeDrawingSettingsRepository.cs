using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.UI.Tests.Fakes;

internal class FakeDrawingSettingsRepository : IDrawingSettingsRepository
{
    public string DrawingName { get; set; } = "Fake.dwg";

    public List<string> Names { get; set; } = ["1:1", "1:50", "1:100", "1:500"];

    public string Current { get; set; } = "1:100";

    // Set to read no drawing settings, e.g. no drawing is open.
    public string? GetFailure { get; set; }

    // Null makes the scale current.
    public OperationResult<string>? SetResult { get; set; }

    public List<string> SetCalls { get; } = [];

    // Null is a unit the application does not support, named by UnitsName.
    public string? CurrentUnits { get; set; } = DrawingUnitOption.MillimetersCode;

    public string UnitsName { get; set; } = "Millimeters";

    // Set to read no units while the scales are read.
    public string? GetUnitsFailure { get; set; }

    // Null sets the units.
    public OperationResult<string>? SetUnitsResult { get; set; }

    public List<string> SetUnitsCalls { get; } = [];

    // The drawing's LUPREC, also out of the supported range.
    public int Precision { get; set; } = 2;

    // Set to read no precision while the scales and units are read.
    public string? GetPrecisionFailure { get; set; }

    // Null sets the precision.
    public OperationResult<int>? SetPrecisionResult { get; set; }

    public List<int> SetPrecisionCalls { get; } = [];

    public List<DrawingTextStyle> TextStyles { get; set; } =
    [
        new DrawingTextStyle { Name = "Standard", Font = "txt.shx" },
        new DrawingTextStyle { Name = "GOST 2.304", Font = "gost_type_a.shx" },
        new DrawingTextStyle { Name = "LP_TEXT", Font = "Arial Narrow" },
    ];

    public string CurrentTextStyle { get; set; } = "Standard";

    // Set to read no text styles while the scales, units and precision are read.
    public string? GetTextStylesFailure { get; set; }

    // Null makes the text style current.
    public OperationResult<string>? SetTextStyleResult { get; set; }

    public List<string> SetTextStyleCalls { get; } = [];

    // Results of the next renames in order; when empty every requested rename is made.
    public Queue<OperationResult<IReadOnlyList<LayerRename>>> RenameResults { get; } = new();

    public List<List<LayerRename>> RenameCalls { get; } = [];

    // The block definitions of each source drawing by path; a missing path fails to read.
    public Dictionary<string, List<BlockDefinitionInfo>> BlockDefinitions { get; } = new(StringComparer.OrdinalIgnoreCase);

    // Results of the next protector block changes in order; when empty every change is made.
    public Queue<OperationResult<bool>> BlockChangeResults { get; } = new();

    public List<ProtectorBlockChange> BlockChangeCalls { get; } = [];

    public OperationResult<string> GetDrawingName() =>
        GetFailure is not null ? OperationResult<string>.Fail(GetFailure) : OperationResult<string>.Ok(DrawingName);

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

    public OperationResult<DrawingUnits> GetUnits()
    {
        var failure = GetFailure ?? GetUnitsFailure;

        return failure is not null
            ? OperationResult<DrawingUnits>.Fail(failure)
            : OperationResult<DrawingUnits>.Ok(new DrawingUnits { Current = CurrentUnits, Name = UnitsName });
    }

    public OperationResult<string> SetUnits(string code)
    {
        SetUnitsCalls.Add(code);

        if (SetUnitsResult is not null)
            return SetUnitsResult;

        CurrentUnits = code;
        UnitsName = DrawingUnitOption.Find(code)?.Name ?? code;
        return OperationResult<string>.Ok(code);
    }

    public OperationResult<int> GetPrecision()
    {
        var failure = GetFailure ?? GetPrecisionFailure;

        return failure is not null ? OperationResult<int>.Fail(failure) : OperationResult<int>.Ok(Precision);
    }

    public OperationResult<int> SetPrecision(int precision)
    {
        SetPrecisionCalls.Add(precision);

        if (SetPrecisionResult is not null)
            return SetPrecisionResult;

        Precision = precision;
        return OperationResult<int>.Ok(precision);
    }

    public OperationResult<DrawingTextStyleList> GetTextStyles()
    {
        var failure = GetFailure ?? GetTextStylesFailure;

        return failure is not null
            ? OperationResult<DrawingTextStyleList>.Fail(failure)
            : OperationResult<DrawingTextStyleList>.Ok(new DrawingTextStyleList { Styles = [.. TextStyles], Current = CurrentTextStyle });
    }

    public OperationResult<string> SetTextStyle(string name)
    {
        SetTextStyleCalls.Add(name);

        if (SetTextStyleResult is not null)
            return SetTextStyleResult;

        CurrentTextStyle = name;
        return OperationResult<string>.Ok(name);
    }

    public OperationResult<IReadOnlyList<LayerRename>> RenameLayers(IReadOnlyList<LayerRename> renames)
    {
        RenameCalls.Add([.. renames]);

        if (RenameResults.Count > 0)
            return RenameResults.Dequeue();

        return OperationResult<IReadOnlyList<LayerRename>>.Ok([.. renames]);
    }

    public OperationResult<IReadOnlyList<BlockDefinitionInfo>> GetBlockDefinitions(string drawingPath) =>
        BlockDefinitions.TryGetValue(drawingPath, out var definitions)
            ? OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Ok([.. definitions])
            : OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Fail($"The drawing \"{drawingPath}\" could not be read.");

    public OperationResult<bool> ChangeProtectorBlock(ProtectorBlockChange change)
    {
        BlockChangeCalls.Add(change);

        return BlockChangeResults.Count > 0 ? BlockChangeResults.Dequeue() : OperationResult<bool>.Ok(true);
    }
}
