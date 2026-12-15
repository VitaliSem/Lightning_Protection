using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;

namespace LP.UI.Tests.Fakes;

internal class FakeLightningProtectorRepository : ILightningProtectorRepository
{
    public string SourceName { get; set; } = "Fake";

    public OperationResult<IReadOnlyList<LightningProtectorListEntry>> GetAllResult { get; set; } =
        OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok([]);

    public OperationResult<string> FocusResult { get; set; } = OperationResult<string>.Ok("", "Focused.");

    public List<int> FocusedNumbers { get; } = [];

    public OperationResult<LightningProtectorBlockData>? InsertResult { get; set; }

    public List<LightningProtectorInsertDto> Inserted { get; } = [];

    public OperationResult<LightningProtectorUpdateResult>? UpdateResult { get; set; }

    public List<(int Number, LightningProtectorBlockUpdateDto Dto, bool RemoveProtectionAreas)> Updated { get; } = [];

    public int AreaCount { get; set; }

    public OperationResult<int>? DeleteResult { get; set; }

    public List<int> Deleted { get; } = [];

    public OperationResult<bool>? ToggleActiveResult { get; set; }

    public List<int> Toggled { get; } = [];

    public OperationResult<Point3D> PickResult { get; set; } = OperationResult<Point3D>.Fail("No position was picked.");

    public int PickCount { get; private set; }

    public OperationResult<IReadOnlyList<LightningProtectorListEntry>> GetAll() => GetAllResult;

    public OperationResult<LightningProtectorBlockData> Insert(LightningProtectorInsertDto dto)
    {
        Inserted.Add(dto);

        if (InsertResult is not null)
            return InsertResult;

        List<LightningProtectorListEntry> entries = [.. GetAllResult.Result ?? []];
        var data = new LightningProtectorBlockData(
            entries.Select(e => e.Data.Number).DefaultIfEmpty(0).Max() + 1,
            dto.Name, dto.Type, dto.HeightM, true, dto.BaseHeightM, dto.Description, dto.Title, dto.DbIdentifier);
        entries.Add(new LightningProtectorListEntry(data, dto.Position));
        GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);

        return OperationResult<LightningProtectorBlockData>.Ok(data);
    }

    public OperationResult<IReadOnlyList<int>>? InsertRepeatedlyResult { get; set; }

    public List<LightningProtectorCatalogInsertDto> CatalogInserted { get; } = [];

    public int CatalogPlacements { get; set; } = 2;

    public OperationResult<IReadOnlyList<int>> InsertRepeatedly(LightningProtectorCatalogInsertDto dto)
    {
        CatalogInserted.Add(dto);

        if (InsertRepeatedlyResult is not null)
            return InsertRepeatedlyResult;

        var numbers = new List<int>();

        for (var i = 0; i < CatalogPlacements; i++)
        {
            List<LightningProtectorListEntry> entries = [.. GetAllResult.Result ?? []];
            var data = new LightningProtectorBlockData(
                entries.Select(e => e.Data.Number).DefaultIfEmpty(0).Max() + 1,
                "MP-" + (i + 1), dto.Type, dto.HeightM, true, null, dto.Description, dto.Title, dto.DbIdentifier);
            entries.Add(new LightningProtectorListEntry(data, new Point3D(i, i)));
            GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);
            numbers.Add(data.Number);
        }

        return OperationResult<IReadOnlyList<int>>.Ok(numbers);
    }

    public OperationResult<LightningProtectorUpdateResult> Update(int number, LightningProtectorBlockUpdateDto dto, bool removeProtectionAreas)
    {
        Updated.Add((number, dto, removeProtectionAreas));

        if (UpdateResult is not null)
            return UpdateResult;

        List<LightningProtectorListEntry> entries = [.. GetAllResult.Result ?? []];
        var index = entries.FindIndex(e => e.Data.Number == number);

        if (index < 0)
            return OperationResult<LightningProtectorUpdateResult>.Fail($"Lightning protector #{number} not found.");

        var data = new LightningProtectorBlockData(
            number, dto.Name, dto.Type, dto.HeightM, dto.IsActive, dto.BaseHeightM, dto.Description, dto.Title,
            entries[index].Data.DbIdentifier);
        entries[index] = new LightningProtectorListEntry(data, entries[index].Position, entries[index].LayoutName);
        GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);

        return OperationResult<LightningProtectorUpdateResult>.Ok(
            new LightningProtectorUpdateResult { Data = data, DeletedAreaCount = removeProtectionAreas ? AreaCount : 0 });
    }

    public OperationResult<bool> LinkResult { get; set; } = OperationResult<bool>.Ok(true);

    public List<(int Number, Guid RecordId)> Linked { get; } = [];

    public OperationResult<bool> Link(int number, Guid recordId)
    {
        Linked.Add((number, recordId));
        return LinkResult;
    }

    public OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecordResult { get; set; } =
        OperationResult<LightningProtectorRecordSyncResult>.Ok(new LightningProtectorRecordSyncResult());

    public List<(LightningProtectorRecord Record, int ExceptNumber, bool RemoveProtectionAreas)> UpdatedFromRecord { get; } = [];

    public OperationResult<LightningProtectorRecordSyncResult> UpdateFromRecord(LightningProtectorRecord record, int exceptNumber,
        bool removeProtectionAreas)
    {
        UpdatedFromRecord.Add((record, exceptNumber, removeProtectionAreas));
        return UpdateFromRecordResult;
    }

    public OperationResult<int> Delete(int number)
    {
        Deleted.Add(number);

        if (DeleteResult is not null)
            return DeleteResult;

        List<LightningProtectorListEntry> entries = [.. GetAllResult.Result ?? []];

        if (entries.RemoveAll(e => e.Data.Number == number) == 0)
            return OperationResult<int>.Fail($"Lightning protector #{number} not found.");

        GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);

        return OperationResult<int>.Ok(AreaCount);
    }

    public OperationResult<bool> ToggleActive(int number)
    {
        Toggled.Add(number);

        if (ToggleActiveResult is not null)
            return ToggleActiveResult;

        List<LightningProtectorListEntry> entries = [.. GetAllResult.Result ?? []];
        var index = entries.FindIndex(e => e.Data.Number == number);

        if (index < 0)
            return OperationResult<bool>.Fail($"Lightning protector #{number} not found.");

        LightningProtectorBlockData old = entries[index].Data;
        var data = new LightningProtectorBlockData(
            number, old.Name, old.Type, old.HeightM, !old.IsActive, old.BaseHeightM, old.Description, old.Title, old.DbIdentifier);
        entries[index] = new LightningProtectorListEntry(data, entries[index].Position, entries[index].LayoutName);
        GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);

        return OperationResult<bool>.Ok(data.IsActive);
    }

    public OperationResult<Point3D> PickPosition()
    {
        PickCount++;
        return PickResult;
    }

    public OperationResult<int> PickProtectorResult { get; set; } = OperationResult<int>.Fail("No lightning protector was picked.");

    public int PickProtectorCount { get; private set; }

    public OperationResult<int> PickProtector()
    {
        PickProtectorCount++;
        return PickProtectorResult;
    }

    public OperationResult<List<int>> PickProtectorsResult { get; set; } = OperationResult<List<int>>.Fail("No lightning protectors were selected.");

    public int PickProtectorsCount { get; private set; }

    public OperationResult<List<int>> PickProtectors()
    {
        PickProtectorsCount++;
        return PickProtectorsResult;
    }

    public OperationResult<string> Focus(int number)
    {
        FocusedNumbers.Add(number);
        return FocusResult;
    }

    public void SetEntries(params LightningProtectorListEntry[] entries) =>
        GetAllResult = OperationResult<IReadOnlyList<LightningProtectorListEntry>>.Ok(entries);

    public static LightningProtectorListEntry Entry(int number, bool isActive = true, string? layoutName = null,
        double x = 0, double y = 0) =>
        new(new LightningProtectorBlockData(number, "MP-" + number, "Rod", 20, isActive), new Point3D(x, y), layoutName);
}
