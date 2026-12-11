using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Data.Providers;
using LP.Data.Providers.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LP.Data.Tests;

public class DbContextOptionsFactoryTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    private static DbContextOptionsFactory CreateFactory() => new DbContextOptionsFactory(DatabaseProviderRegistry.CreateDefault());

    private sealed class TestContext : DbContext
    {
        public TestContext(DbContextOptions<TestContext> options) : base(options)
        {
        }
    }

    private sealed class FakeProvider : IDatabaseProvider
    {
        public string Name => "Fake";
        public string? ConfiguredConnectionString { get; private set; }

        public OperationResult<bool> Prepare(string connectionString) => OperationResult<bool>.Ok(true);

        public void Configure(DbContextOptionsBuilder builder, string connectionString) => ConfiguredConnectionString = connectionString;
    }

    [Fact]
    public void Create_Sqlite_ReturnsOptionsOfSqliteContext()
    {
        var options = SqliteDatabaseProvider.CreateOptions(Path.Combine(_folder.Path, "test.sqlite"));

        var result = CreateFactory().Create<TestContext>(options);

        Assert.True(result.IsSuccess);
        using var context = new TestContext(result.Result);
        Assert.True(context.Database.IsSqlite());
        Assert.Equal(options.ConnectionString, context.Database.GetConnectionString());
    }

    [Fact]
    public void Create_ProviderNameInOtherCase_FindsProvider()
    {
        var options = SqliteDatabaseProvider.CreateOptions(Path.Combine(_folder.Path, "test.sqlite"));

        var result = CreateFactory().Create<TestContext>(new DatabaseOptions("SQLITE", options.ConnectionString));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_UnknownProvider_Fails()
    {
        var result = CreateFactory().Create<TestContext>(new DatabaseOptions("PostgreSql", "Host=localhost"));

        Assert.False(result.IsSuccess);
        Assert.Contains("PostgreSql", result.Message);
    }

    [Fact]
    public void Create_NoProvider_Fails()
    {
        var result = CreateFactory().Create<TestContext>(new DatabaseOptions(null!, "Data Source=:memory:"));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Create_NoConnectionString_Fails()
    {
        var result = CreateFactory().Create<TestContext>(new DatabaseOptions("Sqlite", " "));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Create_RegisteredProvider_IsConfiguredWithConnectionString()
    {
        var provider = new FakeProvider();
        var registry = new DatabaseProviderRegistry();
        registry.Register(provider);

        var result = new DbContextOptionsFactory(registry).Create<TestContext>(new DatabaseOptions("Fake", "Server=fake"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Server=fake", provider.ConfiguredConnectionString);
    }
}
