using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.ProtectionAreas;

namespace LP.UI.Tests.Fakes;

internal class FakeProtectionAreaRepository : IProtectionAreaRepository
{
    // Single-rod areas per protector number; a successful build adds one (or replaces them).
    public Dictionary<int, int> AreaCounts { get; } = new();

    public OperationResult<int>? CountResult { get; set; }

    public List<int> Counted { get; } = [];

    public OperationResult<string>? BuildResult { get; set; }

    public List<SingleRodProtectionAreaBuildDto> Built { get; } = [];

    public OperationResult<int> CountSingleRodAreas(int number)
    {
        Counted.Add(number);

        return CountResult ?? OperationResult<int>.Ok(AreaCounts.TryGetValue(number, out var count) ? count : 0);
    }

    public OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto)
    {
        Built.Add(dto);

        if (BuildResult is not null)
            return BuildResult;

        AreaCounts[dto.Number] = (dto.RemoveExisting || !AreaCounts.TryGetValue(dto.Number, out var count) ? 0 : count) + 1;

        return OperationResult<string>.Ok($"Protection area of lightning protector #{dto.Number} built.");
    }

    public Dictionary<(int, int), int> DoubleRodAreaCounts { get; } = new();

    public OperationResult<int>? CountDoubleRodResult { get; set; }

    public List<(int Number1, int Number2)> CountedDoubleRod { get; } = [];

    public OperationResult<string>? BuildDoubleRodResult { get; set; }

    public List<DoubleRodProtectionAreaBuildDto> BuiltDoubleRod { get; } = [];

    public OperationResult<int> CountDoubleRodAreas(int number1, int number2)
    {
        CountedDoubleRod.Add((number1, number2));

        return CountDoubleRodResult ??
               OperationResult<int>.Ok(DoubleRodAreaCounts.TryGetValue(PairKey(number1, number2), out var count) ? count : 0);
    }

    public OperationResult<string> BuildDoubleRod(DoubleRodProtectionAreaBuildDto dto)
    {
        BuiltDoubleRod.Add(dto);

        if (BuildDoubleRodResult is not null)
            return BuildDoubleRodResult;

        var key = PairKey(dto.Number1, dto.Number2);
        DoubleRodAreaCounts[key] = (dto.RemoveExisting || !DoubleRodAreaCounts.TryGetValue(key, out var count) ? 0 : count) + 1;

        return OperationResult<string>.Ok($"Protection area of the double rod #{dto.Number1} – #{dto.Number2} built.");
    }

    public Dictionary<(int, int), int> SingleWireAreaCounts { get; } = new();

    public OperationResult<int>? CountSingleWireResult { get; set; }

    public List<(int Number1, int Number2)> CountedSingleWire { get; } = [];

    public OperationResult<string>? BuildSingleWireResult { get; set; }

    public List<SingleWireProtectionAreaBuildDto> BuiltSingleWire { get; } = [];

    public Dictionary<(int, int), double> SpanLengths { get; } = new();

    public OperationResult<double>? SpanLengthResult { get; set; }

    public OperationResult<int> CountSingleWireAreas(int number1, int number2)
    {
        CountedSingleWire.Add((number1, number2));

        return CountSingleWireResult ??
               OperationResult<int>.Ok(SingleWireAreaCounts.TryGetValue(PairKey(number1, number2), out var count) ? count : 0);
    }

    public OperationResult<string> BuildSingleWire(SingleWireProtectionAreaBuildDto dto)
    {
        BuiltSingleWire.Add(dto);

        if (BuildSingleWireResult is not null)
            return BuildSingleWireResult;

        var key = PairKey(dto.Number1, dto.Number2);
        SingleWireAreaCounts[key] = (dto.RemoveExisting || !SingleWireAreaCounts.TryGetValue(key, out var count) ? 0 : count) + 1;

        return OperationResult<string>.Ok($"Protection area of the wire #{dto.Number1} – #{dto.Number2} built.");
    }

    public OperationResult<double> GetSpanLength(int number1, int number2) =>
        SpanLengthResult ?? OperationResult<double>.Ok(SpanLengths.TryGetValue(PairKey(number1, number2), out var length) ? length : 0);

    public List<HashSet<int>> CombinedAreas { get; } = [];

    public OperationResult<int>? CountCombinedResult { get; set; }

    public List<List<int>> CountedCombined { get; } = [];

    public OperationResult<string>? BuildCombinedResult { get; set; }

    public List<CombinedProtectionAreaBuildDto> BuiltCombined { get; } = [];

    public OperationResult<int> CountCombinedAreas(IReadOnlyList<int> numbers)
    {
        CountedCombined.Add(numbers.ToList());

        return CountCombinedResult ?? OperationResult<int>.Ok(CombinedAreas.Count(a => a.SetEquals(numbers)));
    }

    public OperationResult<string> BuildCombined(CombinedProtectionAreaBuildDto dto)
    {
        BuiltCombined.Add(dto);

        if (BuildCombinedResult is not null)
            return BuildCombinedResult;

        if (dto.RemoveExisting)
            CombinedAreas.RemoveAll(a => a.SetEquals(dto.Numbers));

        CombinedAreas.Add([.. dto.Numbers]);

        return OperationResult<string>.Ok("Combined protection area built.");
    }

    public List<ProtectionAreaListEntry> Areas { get; } = [];

    public OperationResult<IReadOnlyList<ProtectionAreaListEntry>>? GetAllResult { get; set; }

    public OperationResult<int>? DeleteResult { get; set; }

    public List<List<string>> Deleted { get; } = [];

    public OperationResult<IReadOnlyList<ProtectionAreaListEntry>> GetAll() =>
        GetAllResult ?? OperationResult<IReadOnlyList<ProtectionAreaListEntry>>.Ok(Areas.ToList());

    public OperationResult<int> Delete(IReadOnlyList<string> areaIds)
    {
        Deleted.Add(areaIds.ToList());

        return DeleteResult ?? OperationResult<int>.Ok(Areas.RemoveAll(a => areaIds.Contains(a.Id)));
    }

    public void SetAreas(params ProtectionAreaListEntry[] areas)
    {
        Areas.Clear();
        Areas.AddRange(areas);
    }

    public static ProtectionAreaListEntry Area(string id, ProtectionAreaKind kind = ProtectionAreaKind.SingleRod, params int[] numbers) =>
        new()
        {
            Id = id,
            Handle = id.ToUpperInvariant(),
            Method = CalculationMethod.SN_4_04_03,
            Kind = kind,
            Reliability = LightningProtectionReliability.P0_990,
            HxM = 5,
            Protectors = (numbers.Length == 0 ? [1] : numbers).Select(n => new ProtectionAreaProtectorEntry(n, "MP-" + n)).ToList(),
        };

    public static (int, int) PairKey(int number1, int number2) => (Math.Min(number1, number2), Math.Max(number1, number2));
}
