using LP.Core.Models.Base;
using LP.Data.Providers;
using LP.Data.Providers.Sqlite;

namespace LP.Data;

public class DatabaseProviderRegistry
{
    private readonly Dictionary<string, IDatabaseProvider> _providers = new(StringComparer.OrdinalIgnoreCase);

    public static DatabaseProviderRegistry CreateDefault()
    {
        var registry = new DatabaseProviderRegistry();
        registry.Register(new SqliteDatabaseProvider());

        return registry;
    }

    public void Register(IDatabaseProvider provider) => _providers[provider.Name] = provider;

    public OperationResult<IDatabaseProvider> Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return OperationResult<IDatabaseProvider>.Fail("No database provider is set.");

        return _providers.TryGetValue(name!, out var provider)
            ? OperationResult<IDatabaseProvider>.Ok(provider)
            : OperationResult<IDatabaseProvider>.Fail($"The database provider '{name}' is not supported.");
    }
}
