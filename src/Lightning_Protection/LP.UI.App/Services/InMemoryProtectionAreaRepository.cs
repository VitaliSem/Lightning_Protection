using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.ProtectionAreas;
using LP.Core.Services;

namespace LP.UI.App.Services;

/// <summary>
/// Protection areas without a drawing: an area is calculated with the real services, so the window reports the same errors,
/// but only the count of areas per protector (or pair of protectors) is kept in memory.
/// </summary>
public class InMemoryProtectionAreaRepository(ILightningProtectorRepository protectors) : IProtectionAreaRepository
{
    private readonly ILightningProtectorRepository _protectors = protectors ?? throw new ArgumentNullException(nameof(protectors));
    private readonly Dictionary<int, int> _singleRodAreaCounts = new();
    private readonly Dictionary<(int, int), int> _doubleRodAreaCounts = new();

    public OperationResult<int> CountSingleRodAreas(int number) =>
        OperationResult<int>.Ok(_singleRodAreaCounts.TryGetValue(number, out var count) ? count : 0);

    public OperationResult<int> CountDoubleRodAreas(int number1, int number2) =>
        OperationResult<int>.Ok(_doubleRodAreaCounts.TryGetValue(PairKey(number1, number2), out var count) ? count : 0);

    public OperationResult<string> BuildSingleRod(SingleRodProtectionAreaBuildDto dto)
    {
        var found = FindToBuildArea(dto.Number);

        if (!found.IsSuccess)
            return OperationResult<string>.Fail(found.Message);

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<string>.Fail(service.Message);

        var area = service.Result.GetSingleRodProtectionArea(ToRod(found.Result), dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<string>.Fail(area.Message);

        var removed = dto.RemoveExisting && _singleRodAreaCounts.TryGetValue(dto.Number, out var count) ? count : 0;
        _singleRodAreaCounts[dto.Number] = (dto.RemoveExisting ? 0 : CountSingleRodAreas(dto.Number).Result) + 1;

        var built = string.Format(CultureInfo.InvariantCulture,
            "Protection area of lightning protector #{0} built at hx = {1:0.##} m (Pз = {2}, {3}) — in memory, no drawing.",
            dto.Number, dto.HxM, FormatReliability(dto.Reliability), GetMethodName(dto.Method));

        return OperationResult<string>.Ok(removed > 0
            ? string.Format(CultureInfo.InvariantCulture, "Removed {0} previous protection area(s) of lightning protector #{1}.\n", removed, dto.Number) + built
            : built);
    }

    public OperationResult<string> BuildDoubleRod(DoubleRodProtectionAreaBuildDto dto)
    {
        if (dto.Number1 == dto.Number2)
            return OperationResult<string>.Fail(string.Format(CultureInfo.InvariantCulture,
                "The double rod needs two different lightning protectors; #{0} was given twice.", dto.Number1));

        var found1 = FindToBuildArea(dto.Number1);

        if (!found1.IsSuccess)
            return OperationResult<string>.Fail(found1.Message);

        var found2 = FindToBuildArea(dto.Number2);

        if (!found2.IsSuccess)
            return OperationResult<string>.Fail(found2.Message);

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<string>.Fail(service.Message);

        var area = service.Result.GetDoubleRodProtectionArea(
            new DoubleRodLightningProtector(ToRod(found1.Result), ToRod(found2.Result)), dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<string>.Fail(area.Message);

        var key = PairKey(dto.Number1, dto.Number2);
        var removed = dto.RemoveExisting && _doubleRodAreaCounts.TryGetValue(key, out var count) ? count : 0;
        _doubleRodAreaCounts[key] = (dto.RemoveExisting ? 0 : CountDoubleRodAreas(dto.Number1, dto.Number2).Result) + 1;

        var built = string.Format(CultureInfo.InvariantCulture,
            "Protection area of the double rod #{0} – #{1} built at hx = {2:0.##} m (Pз = {3}, {4}) — in memory, no drawing.",
            dto.Number1, dto.Number2, dto.HxM, FormatReliability(dto.Reliability), GetMethodName(dto.Method));

        return OperationResult<string>.Ok(removed > 0
            ? string.Format(CultureInfo.InvariantCulture, "Removed {0} previous protection area(s) of the double rod #{1} – #{2}.\n",
                removed, dto.Number1, dto.Number2) + built
            : built);
    }

    private OperationResult<LightningProtectorListEntry> FindToBuildArea(int number)
    {
        var entry = _protectors.GetAll().Result?.FirstOrDefault(e => e.Data.Number == number);

        if (entry is null)
            return OperationResult<LightningProtectorListEntry>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} not found.", number));

        if (!entry.Data.IsActive)
            return OperationResult<LightningProtectorListEntry>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is inactive; activate it to build its protection area.", number));

        return OperationResult<LightningProtectorListEntry>.Ok(entry);
    }

    private static SingleRodLightningProtector ToRod(LightningProtectorListEntry entry) =>
        new(entry.Position, LightningProtectorBlockService.GetProtectorHeight(entry.Data));

    private static (int, int) PairKey(int number1, int number2) => (Math.Min(number1, number2), Math.Max(number1, number2));

    private static string FormatReliability(LightningProtectionReliability reliability) =>
        ReliabilityHelper.ToValue(reliability).ToString("0.000", CultureInfo.InvariantCulture);

    private static string GetMethodName(CalculationMethod method) =>
        CalculationMethodOption.All.First(o => o.Method == method).Name;
}
