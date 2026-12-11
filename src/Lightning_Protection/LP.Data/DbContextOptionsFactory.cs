using LP.Core.Models.Base;
using LP.Core.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace LP.Data;

public class DbContextOptionsFactory(DatabaseProviderRegistry registry)
{
    /// <summary>
    /// Builds the EF options of a context for the provider the database options select,
    /// once the provider has prepared what the database needs to be opened.
    /// </summary>
    public OperationResult<DbContextOptions<TContext>> Create<TContext>(DatabaseOptions options) where TContext : DbContext
    {
        var found = registry.Find(options.Provider);

        if (!found.IsSuccess)
            return OperationResult<DbContextOptions<TContext>>.Fail(found.Message, found.Exception);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            return OperationResult<DbContextOptions<TContext>>.Fail("No database connection string is set.");

        var provider = found.Result;

        var prepared = provider.Prepare(options.ConnectionString);

        if (!prepared.IsSuccess)
            return OperationResult<DbContextOptions<TContext>>.Fail(prepared.Message, prepared.Exception);

        try
        {
            var builder = new DbContextOptionsBuilder<TContext>();
            provider.Configure(builder, options.ConnectionString);

            return OperationResult<DbContextOptions<TContext>>.Ok(builder.Options);
        }
        catch (Exception ex)
        {
            return OperationResult<DbContextOptions<TContext>>.Fail($"The database provider '{provider.Name}' cannot be configured: {ex.Message}", ex);
        }
    }
}
