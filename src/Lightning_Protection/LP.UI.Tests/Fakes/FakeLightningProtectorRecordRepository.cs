using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Services;

namespace LP.UI.Tests.Fakes;

// Keeps the records in memory with the rules of the real repository; a set failure message fails every operation.
internal class FakeLightningProtectorRecordRepository : ILightningProtectorRecordRepository
{
    public List<LightningProtectorRecord> Records { get; } = [];

    public string? Failure { get; set; }

    public List<Guid> Deleted { get; } = [];

    public LightningProtectorRecord Add(string name, string type = "Air rod", double heightM = 30, string? description = null)
    {
        var record = new LightningProtectorRecord(Guid.NewGuid(), name, type, heightM, description!, DateTime.UtcNow);
        Records.Add(record);
        return record;
    }

    public OperationResult<LightningProtectorRecord> Create(LightningProtectorRecordDto dto)
    {
        if (Failure is not null)
            return OperationResult<LightningProtectorRecord>.Fail(Failure);

        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message);

        var values = validated.Result;
        return OperationResult<LightningProtectorRecord>.Ok(Add(values.Title, values.Type, values.HeightM, values.Description));
    }

    public OperationResult<LightningProtectorRecord> Update(Guid id, LightningProtectorRecordDto dto)
    {
        if (Failure is not null)
            return OperationResult<LightningProtectorRecord>.Fail(Failure);

        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message);

        var index = Records.FindIndex(r => r.Id == id);

        if (index < 0)
            return OperationResult<LightningProtectorRecord>.Fail("Not found.");

        var values = validated.Result;
        var updated = new LightningProtectorRecord(id, values.Title, values.Type, values.HeightM, values.Description, Records[index].CreatedAt);
        Records[index] = updated;

        return OperationResult<LightningProtectorRecord>.Ok(updated);
    }

    public OperationResult<bool> Delete(Guid id)
    {
        if (Failure is not null)
            return OperationResult<bool>.Fail(Failure);

        Deleted.Add(id);
        return Records.RemoveAll(r => r.Id == id) > 0 ? OperationResult<bool>.Ok(true) : OperationResult<bool>.Fail("Not found.");
    }

    public OperationResult<IReadOnlyList<LightningProtectorRecord>> GetAll() =>
        Failure is not null
            ? OperationResult<IReadOnlyList<LightningProtectorRecord>>.Fail(Failure)
            : OperationResult<IReadOnlyList<LightningProtectorRecord>>.Ok(Records.ToList());

    public OperationResult<int> Count() => OperationResult<int>.Ok(Records.Count);
}
