using System.Globalization;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.ProtectionAreas;
using LP.Core.Services;

namespace LP.UI.App.Services;

/// <summary>
/// Protection areas without a drawing: an area is calculated with the real services, so the window reports the same errors,
/// but only the count of areas per protector is kept in memory.
/// </summary>
public class InMemoryProtectionAreaRepository(ILightningProtectorRepository protectors) : IProtectionAreaRepository
{
    private readonly ILightningProtectorRepository _protectors = protectors ?? throw new ArgumentNullException(nameof(protectors));
    private readonly Dictionary<int, int> _singleRodAreaCounts = new();

    public OperationResult<int> CountSingleRodAreas(int number) =>
        OperationResult<int>.Ok(_singleRodAreaCounts.TryGetValue(number, out var count) ? count : 0);

    public OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto)
    {
        var entry = _protectors.GetAll().Result?.FirstOrDefault(e => e.Data.Number == dto.Number);

        if (entry is null)
            return OperationResult<string>.Fail(string.Format(CultureInfo.InvariantCulture, "Lightning protector #{0} not found.", dto.Number));

        if (!entry.Data.IsActive)
            return OperationResult<string>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is inactive; activate it to build its protection area.", dto.Number));

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<string>.Fail(service.Message);

        var rod = new SingleRodLightningProtector(entry.Position, LightningProtectorBlockService.GetProtectorHeight(entry.Data));
        var area = service.Result.GetSingleRodProtectionArea(rod, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<string>.Fail(area.Message);

        var removed = dto.RemoveExisting && _singleRodAreaCounts.TryGetValue(dto.Number, out var count) ? count : 0;
        _singleRodAreaCounts[dto.Number] = (dto.RemoveExisting ? 0 : CountSingleRodAreas(dto.Number).Result) + 1;

        var method = CalculationMethodOption.All.First(o => o.Method == dto.Method);
        var built = string.Format(CultureInfo.InvariantCulture,
            "Protection area of lightning protector #{0} built at hx = {1:0.##} m (Pз = {2}, {3}) — in memory, no drawing.",
            dto.Number, dto.HxM, ReliabilityHelper.ToValue(dto.Reliability).ToString("0.000", CultureInfo.InvariantCulture),
            method.Name);

        return OperationResult<string>.Ok(removed > 0
            ? string.Format(CultureInfo.InvariantCulture, "Removed {0} previous protection area(s) of lightning protector #{1}.\n", removed, dto.Number) + built
            : built);
    }
}
