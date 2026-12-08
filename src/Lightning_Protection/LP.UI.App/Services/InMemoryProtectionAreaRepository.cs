using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.LightningProtectors.DoubleRod;
using LP.Core.Models.LightningProtectors.SingleRod;
using LP.Core.Models.LightningProtectors.SingleWire;
using LP.Core.Models.ProtectionAreas;
using LP.Core.Services;

namespace LP.UI.App.Services;

/// <summary>
/// Protection areas without a drawing: an area is calculated with the real services, so the window reports the same errors,
/// but only the description of each area (kind, protectors, hx, reliability, method) is kept in memory.
/// </summary>
public class InMemoryProtectionAreaRepository : IProtectionAreaRepository
{
    private readonly ILightningProtectorRepository _protectors;
    private readonly List<AreaRecord> _areas = [];
    private int _nextHandle = 0x2A0;

    public InMemoryProtectionAreaRepository(ILightningProtectorRepository protectors)
    {
        _protectors = protectors ?? throw new ArgumentNullException(nameof(protectors));

        AddArea(ProtectionAreaKind.SingleRod, [1], 0, LightningProtectionReliability.P0_990);
        AddArea(ProtectionAreaKind.DoubleRod, [2, 3], 5, LightningProtectionReliability.P0_990);
        AddArea(ProtectionAreaKind.SingleWire, [4, 5], 3, LightningProtectionReliability.P0_900);
        AddArea(ProtectionAreaKind.Combined, [6, 7, 8, 9, 10], 0, LightningProtectionReliability.P0_999);
    }

    public OperationResult<int> CountSingleRodAreas(int number) =>
        OperationResult<int>.Ok(_areas.Count(a => IsSameArea(a, ProtectionAreaKind.SingleRod, [number])));

    public OperationResult<int> CountDoubleRodAreas(int number1, int number2) =>
        OperationResult<int>.Ok(_areas.Count(a => IsSameArea(a, ProtectionAreaKind.DoubleRod, [number1, number2])));

    public OperationResult<int> CountSingleWireAreas(int number1, int number2) =>
        OperationResult<int>.Ok(_areas.Count(a => IsSameArea(a, ProtectionAreaKind.SingleWire, [number1, number2])));

    public OperationResult<int> CountCombinedAreas(IReadOnlyList<int> numbers) =>
        OperationResult<int>.Ok(_areas.Count(a => IsSameArea(a, ProtectionAreaKind.Combined, numbers)));

    public OperationResult<IReadOnlyList<ProtectionAreaListEntry>> GetAll()
    {
        var names = (_protectors.GetAll().Result ?? []).ToDictionary(e => e.Data.Number, e => e.Data.Name);

        return OperationResult<IReadOnlyList<ProtectionAreaListEntry>>.Ok(_areas
            .Select(a => new ProtectionAreaListEntry
            {
                Id = a.Id,
                Handle = a.Handle,
                Method = a.Method,
                Kind = a.Kind,
                Reliability = a.Reliability,
                HxM = a.HxM,
                Protectors = a.Numbers
                    .Select(n => new ProtectionAreaProtectorEntry(n, names.TryGetValue(n, out var name) ? name : null))
                    .ToList(),
            })
            .ToList());
    }

    public OperationResult<int> Delete(IReadOnlyList<string> areaIds)
    {
        var removed = _areas.RemoveAll(a => areaIds.Contains(a.Id));

        return removed > 0
            ? OperationResult<int>.Ok(removed)
            : OperationResult<int>.Fail("The selected protection areas are no longer in memory.");
    }

    public int RemoveByProtector(int number) => _areas.RemoveAll(a => a.Numbers.Contains(number));

    public OperationResult<double> GetSpanLength(int number1, int number2)
    {
        var entries = _protectors.GetAll().Result ?? [];
        var entry1 = entries.FirstOrDefault(e => e.Data.Number == number1);
        var entry2 = entries.FirstOrDefault(e => e.Data.Number == number2);

        if (entry1 is null || entry2 is null)
            return OperationResult<double>.Fail(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} not found.", entry1 is null ? number1 : number2));

        return OperationResult<double>.Ok(GeometryService.Get2DDistance(entry1.Position, entry2.Position));
    }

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

        var removed = ReplaceArea(ProtectionAreaKind.SingleRod, [dto.Number], dto.HxM, dto.Reliability, dto.Method, dto.RemoveExisting);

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

        var removed = ReplaceArea(ProtectionAreaKind.DoubleRod, [dto.Number1, dto.Number2], dto.HxM, dto.Reliability, dto.Method,
            dto.RemoveExisting);

        var built = string.Format(CultureInfo.InvariantCulture,
            "Protection area of the double rod #{0} – #{1} built at hx = {2:0.##} m (Pз = {3}, {4}) — in memory, no drawing.",
            dto.Number1, dto.Number2, dto.HxM, FormatReliability(dto.Reliability), GetMethodName(dto.Method));

        return OperationResult<string>.Ok(removed > 0
            ? string.Format(CultureInfo.InvariantCulture, "Removed {0} previous protection area(s) of the double rod #{1} – #{2}.\n",
                removed, dto.Number1, dto.Number2) + built
            : built);
    }

    public OperationResult<string> BuildSingleWire(SingleWireProtectionAreaBuildDto dto)
    {
        if (dto.Number1 == dto.Number2)
            return OperationResult<string>.Fail(string.Format(CultureInfo.InvariantCulture,
                "The wire needs two different suspension points; #{0} was given twice.", dto.Number1));

        var found1 = FindToBuildArea(dto.Number1);

        if (!found1.IsSuccess)
            return OperationResult<string>.Fail(found1.Message);

        var found2 = FindToBuildArea(dto.Number2);

        if (!found2.IsSuccess)
            return OperationResult<string>.Fail(found2.Message);

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<string>.Fail(service.Message);

        var wire = new SingleWireLightningProtector(
            found1.Result.Position, LightningProtectorBlockService.GetProtectorHeight(found1.Result.Data),
            found2.Result.Position, LightningProtectorBlockService.GetProtectorHeight(found2.Result.Data));
        var area = service.Result.GetSingleWireProtectionArea(wire, dto.Reliability, dto.HxM);

        if (!area.IsSuccess)
            return OperationResult<string>.Fail(area.Message);

        var removed = ReplaceArea(ProtectionAreaKind.SingleWire, [dto.Number1, dto.Number2], dto.HxM, dto.Reliability, dto.Method,
            dto.RemoveExisting);

        var built = string.Format(CultureInfo.InvariantCulture,
            "Protection area of the wire #{0} – #{1} built at hx = {2:0.##} m (Pз = {3}, {4}) — in memory, no drawing.",
            dto.Number1, dto.Number2, dto.HxM, FormatReliability(dto.Reliability), GetMethodName(dto.Method));

        return OperationResult<string>.Ok(removed > 0
            ? string.Format(CultureInfo.InvariantCulture, "Removed {0} previous protection area(s) of the wire #{1} – #{2}.\n",
                removed, dto.Number1, dto.Number2) + built
            : built);
    }

    public OperationResult<string> BuildCombined(CombinedProtectionAreaBuildDto dto)
    {
        var numbers = dto.Numbers.Distinct().ToList();

        if (numbers.Count < 2)
            return OperationResult<string>.Fail("A combined protection area needs at least two different lightning protectors.");

        var rods = new List<SingleRodLightningProtector>();

        foreach (var number in numbers)
        {
            var found = FindToBuildArea(number);

            if (!found.IsSuccess)
                return OperationResult<string>.Fail(found.Message);

            rods.Add(ToRod(found.Result));
        }

        var service = LightningProtectionServiceFactory.Create(dto.Method);

        if (!service.IsSuccess)
            return OperationResult<string>.Fail(service.Message);

        var areas = service.Result.GetCombinedProtectionAreas(rods, dto.Reliability, dto.HxM);

        if (!areas.IsSuccess)
            return OperationResult<string>.Fail(areas.Message);

        var lines = new List<string>();
        var paired = areas.Result.Pairs.SelectMany(p => new[] { numbers[p.Index1], numbers[p.Index2] }).Distinct().OrderBy(n => n).ToList();

        var removed = dto.RemoveExisting ? _areas.RemoveAll(a => IsSameArea(a, ProtectionAreaKind.Combined, numbers)) : 0;
        AddArea(ProtectionAreaKind.Combined, paired, dto.HxM, dto.Reliability, dto.Method);

        if (removed > 0)
            lines.Add(string.Format(CultureInfo.InvariantCulture,
                "Removed {0} previous combined protection area(s) of these lightning protectors.", removed));

        foreach (var skipped in areas.Result.SkippedPairs)
            lines.Add(string.Format(CultureInfo.InvariantCulture, "Left out pair #{0} – #{1}: {2}",
                numbers[skipped.Index1], numbers[skipped.Index2], skipped.Message));

        if (areas.Result.UnpairedIndices.Count > 0)
            lines.Add(string.Format(CultureInfo.InvariantCulture,
                "Lightning protector(s) {0} work as a double rod with none of the listed protectors and are left out of the combined area.",
                FormatNumbers(areas.Result.UnpairedIndices.Select(i => numbers[i]))));

        lines.Add(string.Format(CultureInfo.InvariantCulture,
            "Combined protection area of lightning protectors {0} built at hx = {1:0.##} m from {2} double rod(s) (Pз = {3}, {4}) — in memory, no drawing.",
            FormatNumbers(paired), dto.HxM, areas.Result.Pairs.Count, FormatReliability(dto.Reliability), GetMethodName(dto.Method)));

        return OperationResult<string>.Ok(string.Join("\n", lines));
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

    private static string FormatNumbers(IEnumerable<int> numbers) => string.Join(", ", numbers.Select(n => "#" + n));

    private int ReplaceArea(ProtectionAreaKind kind, IReadOnlyList<int> numbers, double hxM, LightningProtectionReliability reliability,
        CalculationMethod method, bool removeExisting)
    {
        var removed = removeExisting ? _areas.RemoveAll(a => IsSameArea(a, kind, numbers)) : 0;

        AddArea(kind, numbers, hxM, reliability, method);

        return removed;
    }

    private void AddArea(ProtectionAreaKind kind, IReadOnlyList<int> numbers, double hxM, LightningProtectionReliability reliability,
        CalculationMethod method = CalculationMethod.SN_4_04_03)
    {
        _areas.Add(new AreaRecord(Guid.NewGuid().ToString("N"), _nextHandle.ToString("X", CultureInfo.InvariantCulture), kind, method,
            reliability, hxM, [.. numbers]));
        _nextHandle += 0x1A;
    }

    private static bool IsSameArea(AreaRecord area, ProtectionAreaKind kind, IReadOnlyList<int> numbers) =>
        area.Kind == kind && area.Numbers.ToHashSet().SetEquals(numbers);

    private sealed record AreaRecord(string Id, string Handle, ProtectionAreaKind Kind, CalculationMethod Method,
        LightningProtectionReliability Reliability, double HxM, List<int> Numbers);

    private static string FormatReliability(LightningProtectionReliability reliability) =>
        ReliabilityHelper.ToValue(reliability).ToString("0.000", CultureInfo.InvariantCulture);

    private static string GetMethodName(CalculationMethod method) =>
        CalculationMethodOption.All.First(o => o.Method == method).Name;
}
