using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Services;
using LP.Data.Constants;
using Microsoft.Data.Sqlite;

namespace LP.Data.Repositories;

/// <summary>The lightning protector records of a SQLite database file, each operation through its own connection.</summary>
public class LightningProtectorRecordRepository(string path, bool createIfMissing) : ILightningProtectorRecordRepository
{
    public OperationResult<LightningProtectorRecord> Create(LightningProtectorRecordDto dto)
    {
        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message, validated.Exception);

        return Execute("created", connection =>
        {
            var values = validated.Result;
            var record = new LightningProtectorRecord(
                Guid.NewGuid(), values.Title, values.Type, values.HeightM, values.Description, DateTime.UtcNow);

            using var command = CreateCommand(connection, SqlConstants.LightningProtectors.Insert);
            AddId(command, record.Id);
            AddValues(command, values);
            command.Parameters.AddWithValue("@created_at", record.CreatedAt);
            command.ExecuteNonQuery();

            return OperationResult<LightningProtectorRecord>.Ok(record);
        });
    }

    public OperationResult<LightningProtectorRecord> Update(Guid id, LightningProtectorRecordDto dto)
    {
        var validated = LightningProtectorRecordService.Validate(dto);

        if (!validated.IsSuccess)
            return OperationResult<LightningProtectorRecord>.Fail(validated.Message, validated.Exception);

        return Execute("updated", connection =>
        {
            var existing = Find(connection, id);

            if (existing == null)
                return OperationResult<LightningProtectorRecord>.Fail(NotFound(id));

            var values = validated.Result;

            using var command = CreateCommand(connection, SqlConstants.LightningProtectors.Update);
            AddId(command, id);
            AddValues(command, values);
            command.ExecuteNonQuery();

            return OperationResult<LightningProtectorRecord>.Ok(new LightningProtectorRecord(
                existing.Id, values.Title, values.Type, values.HeightM, values.Description, existing.CreatedAt));
        });
    }

    public OperationResult<bool> Delete(Guid id) =>
        Execute("deleted", connection =>
        {
            using var command = CreateCommand(connection, SqlConstants.LightningProtectors.Delete);
            AddId(command, id);

            return command.ExecuteNonQuery() == 0
                ? OperationResult<bool>.Fail(NotFound(id))
                : OperationResult<bool>.Ok(true);
        });

    public OperationResult<IReadOnlyList<LightningProtectorRecord>> GetAll() =>
        Execute("read", connection =>
        {
            var records = new List<LightningProtectorRecord>();

            using var command = CreateCommand(connection, SqlConstants.LightningProtectors.SelectAll);
            using var reader = command.ExecuteReader();

            while (reader.Read())
                records.Add(ToRecord(reader));

            return OperationResult<IReadOnlyList<LightningProtectorRecord>>.Ok(records);
        });

    public OperationResult<int> Count() =>
        Execute("counted", connection =>
        {
            using var command = CreateCommand(connection, SqlConstants.LightningProtectors.Count);

            return OperationResult<int>.Ok(Convert.ToInt32(command.ExecuteScalar()));
        });

    /// <summary>
    /// Runs an operation on a new connection of a database whose schema is up to date,
    /// turning a failure to open it or to run the operation into a failed result.
    /// </summary>
    private OperationResult<T> Execute<T>(string action, Func<SqliteConnection, OperationResult<T>> operation)
    {
        var opened = SqliteDatabase.Open(path, createIfMissing);

        if (!opened.IsSuccess)
            return OperationResult<T>.Fail($"The lightning protectors cannot be {action}: {opened.Message}", opened.Exception);

        try
        {
            using var connection = opened.Result;

            return operation(connection);
        }
        catch (Exception ex)
        {
            return OperationResult<T>.Fail($"The lightning protectors cannot be {action}: {ex.GetBaseException().Message}", ex);
        }
    }

    private static LightningProtectorRecord? Find(SqliteConnection connection, Guid id)
    {
        using var command = CreateCommand(connection, SqlConstants.LightningProtectors.SelectById);
        AddId(command, id);

        using var reader = command.ExecuteReader();

        return reader.Read() ? ToRecord(reader) : null;
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string sql)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        return command;
    }

    // Ids are kept as upper-case GUID text
    private static void AddId(SqliteCommand command, Guid id) =>
        command.Parameters.AddWithValue("@id", id.ToString().ToUpperInvariant());

    private static void AddValues(SqliteCommand command, LightningProtectorRecordDto values)
    {
        command.Parameters.AddWithValue("@name", values.Title);
        command.Parameters.AddWithValue("@type", values.Type);
        command.Parameters.AddWithValue("@height", values.HeightM);
        command.Parameters.AddWithValue("@description", (object?)values.Description ?? DBNull.Value);
    }

    private static string NotFound(Guid id) => $"The lightning protector '{id}' is not found.";

    // SQLite keeps no DateTimeKind; the creation time is always written in UTC
    private static LightningProtectorRecord ToRecord(SqliteDataReader reader) =>
        new(Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetDouble(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc));
}
