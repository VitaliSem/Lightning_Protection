using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;

namespace LP.UI.App.Services;

// Drawing settings without a drawing: a sample scale list whose current scale, the units and the precision are kept in memory.
public class InMemoryDrawingSettingsRepository : IDrawingSettingsRepository
{
    private readonly List<string> _scales = ["1:1", "1:50", "1:100", "1:200", "1:500"];
    private string _current = "1:100";
    private DrawingUnitOption _units = DrawingUnitOption.Find(DrawingUnitOption.MillimetersCode)!;
    private int _precision = 2;

    public OperationResult<string> GetDrawingName() => OperationResult<string>.Ok("Sample.dwg");

    public OperationResult<DrawingScaleList> GetScales() =>
        OperationResult<DrawingScaleList>.Ok(new DrawingScaleList { Names = [.. _scales], Current = _current });

    public OperationResult<string> SetCurrentScale(string name)
    {
        if (!_scales.Contains(name))
            return OperationResult<string>.Fail($"The drawing has no scale \"{name}\".");

        _current = name;
        return OperationResult<string>.Ok(name);
    }

    public OperationResult<DrawingUnits> GetUnits() =>
        OperationResult<DrawingUnits>.Ok(new DrawingUnits { Current = _units.Code, Name = _units.Name });

    public OperationResult<string> SetUnits(string code)
    {
        var units = DrawingUnitOption.Find(code);

        if (units is null)
            return OperationResult<string>.Fail($"The drawing units \"{code}\" are not supported.");

        _units = units;
        return OperationResult<string>.Ok(units.Code);
    }

    public OperationResult<int> GetPrecision() => OperationResult<int>.Ok(_precision);

    public OperationResult<int> SetPrecision(int precision)
    {
        if (!DrawingPrecision.IsSupported(precision))
            return OperationResult<int>.Fail($"The drawing precision {precision} is not supported.");

        _precision = precision;
        return OperationResult<int>.Ok(precision);
    }

    public OperationResult<IReadOnlyList<LayerRename>> RenameLayers(IReadOnlyList<LayerRename> renames) =>
        OperationResult<IReadOnlyList<LayerRename>>.Ok([]);

    // Any drawing named "empty" has no blocks; every other one lists sample definitions, one repeating an application attribute.
    public OperationResult<IReadOnlyList<BlockDefinitionInfo>> GetBlockDefinitions(string drawingPath) =>
        System.IO.Path.GetFileNameWithoutExtension(drawingPath).Equals("empty", StringComparison.OrdinalIgnoreCase)
            ? OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Ok([])
            : OperationResult<IReadOnlyList<BlockDefinitionInfo>>.Ok(
            [
                new BlockDefinitionInfo { Name = "LP_ROD_STD", Handle = "1F3A" },
                new BlockDefinitionInfo { Name = "LP_MAST_LATTICE", Handle = "1F42", AttributeTags = ["MARK"] },
                new BlockDefinitionInfo { Name = "LP_ROD_TAGGED", Handle = "1F4B", AttributeTags = ["NAME"] },
            ]);

    public OperationResult<bool> ChangeProtectorBlock(ProtectorBlockChange change) => OperationResult<bool>.Ok(false);
}
