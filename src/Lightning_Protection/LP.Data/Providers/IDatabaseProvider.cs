using LP.Core.Models.Base;
using Microsoft.EntityFrameworkCore;

namespace LP.Data.Providers;

public interface IDatabaseProvider
{
    string Name { get; }

    OperationResult<bool> Prepare(string connectionString);

    void Configure(DbContextOptionsBuilder builder, string connectionString);
}
