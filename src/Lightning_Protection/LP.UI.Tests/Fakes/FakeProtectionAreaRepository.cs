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
}
