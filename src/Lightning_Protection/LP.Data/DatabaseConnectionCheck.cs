using LP.Core.Models.Base;
using LP.Core.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace LP.Data;

public class DatabaseConnectionCheck(DbContextOptionsFactory optionsFactory)
{
    /// <summary>
    /// Opens and closes the database through an EF context with no entities;
    /// a database file that does not exist yet is created empty.
    /// </summary>
    public OperationResult<bool> Check(DatabaseOptions options)
    {
        var created = optionsFactory.Create<ProbeContext>(options);

        if (!created.IsSuccess)
            return OperationResult<bool>.Fail(created.Message, created.Exception);

        try
        {
            using (var context = new ProbeContext(created.Result))
            {
                context.Database.OpenConnection();
                context.Database.CloseConnection();
            }

            return OperationResult<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            return OperationResult<bool>.Fail($"The database cannot be opened: {ex.Message}", ex);
        }
    }

    private sealed class ProbeContext(DbContextOptions<ProbeContext> options) : DbContext(options);
}
