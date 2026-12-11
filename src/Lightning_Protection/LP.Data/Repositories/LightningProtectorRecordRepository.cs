using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Services;
using LP.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LP.Data.Repositories;

/// <summary>The lightning protector records, each operation through its own context.</summary>
public class LightningProtectorRecordRepository(DbContextOptionsFactory optionsFactory, DatabaseOptions options)
    : ILightningProtectorRecordRepository
{
    public OperationResult<LightningProtectorRecord> Create(LightningProtectorRecordDto dto)
    {
        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message, validated.Exception);

        return Execute("created", context =>
        {
            var entity = new LightningProtectorEntity
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            };
            Apply(entity, validated.Result);

            context.LightningProtectors.Add(entity);
            context.SaveChanges();

            return OperationResult<LightningProtectorRecord>.Ok(ToRecord(entity));
        });
    }

    public OperationResult<LightningProtectorRecord> Update(Guid id, LightningProtectorRecordDto dto)
    {
        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message, validated.Exception);

        return Execute("updated", context =>
        {
            var entity = context.LightningProtectors.Find(id);

            if (entity == null)
                return OperationResult<LightningProtectorRecord>.Fail(NotFound(id));

            Apply(entity, validated.Result);
            context.SaveChanges();

            return OperationResult<LightningProtectorRecord>.Ok(ToRecord(entity));
        });
    }

    public OperationResult<bool> Delete(Guid id) =>
        Execute("deleted", context =>
        {
            var entity = context.LightningProtectors.Find(id);

            if (entity == null)
                return OperationResult<bool>.Fail(NotFound(id));

            context.LightningProtectors.Remove(entity);
            context.SaveChanges();

            return OperationResult<bool>.Ok(true);
        });

    public OperationResult<IReadOnlyList<LightningProtectorRecord>> GetAll() =>
        Execute("read", context =>
        {
            IReadOnlyList<LightningProtectorRecord> records = context.LightningProtectors
                .AsNoTracking()
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Name)
                .Select(ToRecord)
                .ToList();

            return OperationResult<IReadOnlyList<LightningProtectorRecord>>.Ok(records);
        });

    public OperationResult<int> Count() =>
        Execute("counted", context => OperationResult<int>.Ok(context.LightningProtectors.Count()));

    /// <summary>
    /// Runs an operation on a new context of a database whose schema has been created,
    /// turning a failure to open it or to run the operation into a failed result.
    /// </summary>
    private OperationResult<T> Execute<T>(string action, Func<LightningProtectionDbContext, OperationResult<T>> operation)
    {
        var created = optionsFactory.Create<LightningProtectionDbContext>(options);

        if (!created.IsSuccess)
            return OperationResult<T>.Fail(created.Message, created.Exception);

        try
        {
            using var context = new LightningProtectionDbContext(created.Result);
            context.Database.EnsureCreated();

            return operation(context);
        }
        catch (Exception ex)
        {
            return OperationResult<T>.Fail($"The lightning protectors cannot be {action}: {ex.Message}", ex);
        }
    }

    private static void Apply(LightningProtectorEntity entity, LightningProtectorRecordDto values)
    {
        entity.Name = values.Name;
        entity.Type = values.Type;
        entity.HeightM = values.HeightM;
        entity.Description = values.Description;
    }

    private static string NotFound(Guid id) => $"The lightning protector '{id}' is not found.";

    private static LightningProtectorRecord ToRecord(LightningProtectorEntity entity) =>
        new(entity.Id, entity.Name, entity.Type, entity.HeightM, entity.Description, entity.CreatedAt);
}
