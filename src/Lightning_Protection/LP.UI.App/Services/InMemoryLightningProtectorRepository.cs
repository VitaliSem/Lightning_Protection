using System.Globalization;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;

namespace LP.UI.App.Services;

/// <summary>
/// Repository that is not connected to a drawing; used to run the window without AutoCAD.
/// Holds sample protectors so the table (empty optional values, paper space, scrolling) can be checked by eye;
/// added protectors are kept in memory, positions cannot be picked.
/// </summary>
public class InMemoryLightningProtectorRepository : ILightningProtectorRepository
{
    private const int SampleCount = 25;

    private readonly List<LightningProtectorListEntry> _entries = CreateSamples();

    public Func<int, int>? RemoveAreas { get; set; }

    public string SourceName => "Not connected to a drawing";

    public OperationResult<IReadOnlyList<LightningProtectorListEntry>> GetAll() =>
        OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(_entries);

    public OperationResult<string> Focus(int number) =>
        OperationResult<string>.Fail($"Not connected to a drawing: lightning protector #{number} cannot be shown.");

    public OperationResult<LightningProtectorBlockData> Insert(LightningProtectorInsertDto dto)
    {
        OperationResult<LightningProtectorBlockData> result = LightningProtectorBlockService.Create(new LightningProtectorBlockCreateDto
        {
            ExistingNumbers = _entries.Select(e => e.Data.Number.ToString(CultureInfo.InvariantCulture)),
            Name = dto.Name,
            Title = dto.Title,
            Type = dto.Type,
            HeightM = dto.HeightM,
            BaseHeightM = dto.BaseHeightM,
            Description = dto.Description,
            DbIdentifier = dto.DbIdentifier,
        });

        if (result.IsSuccess)
            _entries.Add(new LightningProtectorListEntry(result.Result, dto.Position));

        return result;
    }

    public OperationResult<LightningProtectorUpdateResult> Update(int number, LightningProtectorBlockUpdateDto dto, bool removeProtectionAreas)
    {
        var index = _entries.FindIndex(e => e.Data.Number == number);

        if (index < 0)
            return OperationResult<LightningProtectorUpdateResult>.Fail($"Lightning protector #{number} not found.");

        LightningProtectorListEntry entry = _entries[index];
        OperationResult<LightningProtectorBlockData> result = LightningProtectorBlockService.Update(entry.Data, dto);

        if (!result.IsSuccess)
            return OperationResult<LightningProtectorUpdateResult>.Fail(result.Message, result.Exception);

        _entries[index] = new LightningProtectorListEntry(result.Result, entry.Position, entry.LayoutName);

        return OperationResult<LightningProtectorUpdateResult>.Ok(new LightningProtectorUpdateResult
        {
            Data = result.Result,
            DeletedAreaCount = removeProtectionAreas ? RemoveAreas?.Invoke(number) ?? 0 : 0,
        });
    }

    public OperationResult<bool> Link(int number, Guid recordId)
    {
        LightningProtectorListEntry? entry = _entries.Find(e => e.Data.Number == number);

        if (entry is null)
            return OperationResult<bool>.Fail($"Lightning protector #{number} not found.");

        entry.Data.DbIdentifier = recordId.ToString();

        return OperationResult<bool>.Ok(true);
    }

    public OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecord(LightningProtectorRecord record, int exceptNumber,
        bool removeProtectionAreas)
    {
        var result = new LightningProtectorRecordSyncResult();

        for (var i = 0; i < _entries.Count; i++)
        {
            LightningProtectorListEntry entry = _entries[i];

            if (entry.Data.Number == exceptNumber || !LightningProtectorBlockService.IsLinkedTo(entry.Data, record.Id))
                continue;

            var updated = LightningProtectorBlockService.ApplyRecord(entry.Data, record);

            if (!updated.IsSuccess)
                return OperationResult<LightningProtectorRecordSyncResult>.Fail(updated.Message, updated.Exception);

            _entries[i] = new LightningProtectorListEntry(updated.Result, entry.Position, entry.LayoutName);
            result.UpdatedCount++;
            result.DeletedAreaCount += removeProtectionAreas ? RemoveAreas?.Invoke(entry.Data.Number) ?? 0 : 0;
        }

        return OperationResult<LightningProtectorRecordSyncResult>.Ok(result);
    }

    public OperationResult<int> Delete(int number)
    {
        if (_entries.RemoveAll(e => e.Data.Number == number) == 0)
            return OperationResult<int>.Fail($"Lightning protector #{number} not found.");

        return OperationResult<int>.Ok(RemoveAreas?.Invoke(number) ?? 0);
    }

    public OperationResult<bool> ToggleActive(int number)
    {
        LightningProtectorListEntry? entry = _entries.Find(e => e.Data.Number == number);

        if (entry is null)
            return OperationResult<bool>.Fail($"Lightning protector #{number} not found.");

        entry.Data.IsActive = !entry.Data.IsActive;

        return OperationResult<bool>.Ok(entry.Data.IsActive);
    }

    public OperationResult<Point3D> PickPosition() =>
        OperationResult<Point3D>.Fail("Not connected to a drawing: enter X and Y instead of picking the position.");

    public OperationResult<IReadOnlyList<int>> InsertRepeatedly(LightningProtectorCatalogInsertDto dto) =>
        OperationResult<IReadOnlyList<int>>.Fail("Not connected to a drawing: add the lightning protector with Add and enter X and Y instead.");

    public OperationResult<int> PickProtector() =>
        OperationResult<int>.Fail("Not connected to a drawing: select the lightning protector from the list instead of picking it.");

    public OperationResult<List<int>> PickProtectors() =>
        OperationResult<List<int>>.Fail("Not connected to a drawing: check the lightning protectors in the list instead of selecting them.");

    private static List<LightningProtectorListEntry> CreateSamples()
    {
        var entries = new List<LightningProtectorListEntry>();

        for (var number = 1; number <= SampleCount; number++)
        {
            var withOptionals = number % 3 != 0;

            var data = new LightningProtectorBlockData(
                number,
                withOptionals ? $"MP-{number}" : "",
                withOptionals ? "Air rod" : "",
                20 + number % 7 * 2.5,
                number % 5 != 0,
                withOptionals ? number % 4 * 0.5 : null,
                withOptionals
                    ? $"Lightning protector {number} on the roof of building {number % 4 + 1}; mounted on a steel mast and grounded to the main earthing loop."
                    : "",
                withOptionals ? $"Building {number % 4 + 1} roof" : "");

            var onLayout = number > SampleCount - 2;

            entries.Add(new LightningProtectorListEntry(
                data,
                onLayout ? new Point3D(120 + number, 80.5) : new Point3D(1000 + number * 12.75, 2500 - number * 8.4),
                onLayout ? "Layout1" : null));
        }

        return entries;
    }
}
