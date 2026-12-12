using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;

namespace LP.UI.Tests.Fakes;

// Every file connects, except those given another state.
internal class FakeDatabaseConnection : IDatabaseConnection
{
    public Dictionary<string, OperationResult<DatabaseConnectionState>> Results { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Checks { get; } = [];

    public OperationResult<DatabaseConnectionState> Check(string path)
    {
        Checks.Add(path);

        return Results.TryGetValue(path, out var result)
            ? result
            : OperationResult<DatabaseConnectionState>.Ok(DatabaseConnectionState.Connected);
    }
}
