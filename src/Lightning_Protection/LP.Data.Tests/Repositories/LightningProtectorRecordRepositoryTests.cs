using LP.Core.Models.Database;
using LP.Core.Services;
using LP.Data.Repositories;
using Microsoft.Data.Sqlite;

namespace LP.Data.Tests.Repositories;

public class LightningProtectorRecordRepositoryTests : IDisposable
{
    private readonly TempFolder _folder = new TempFolder();

    public void Dispose() => _folder.Dispose();

    private string DatabasePath => Path.Combine(_folder.Path, "Data", "test.sqlite");

    private LightningProtectorRecordRepository CreateRepository() => new LightningProtectorRecordRepository(DatabasePath, createIfMissing: true);

    private void Execute(string sql)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);

        using (var connection = new SqliteConnection($"Data Source={DatabasePath}"))
        {
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
    }

    private static LightningProtectorRecordDto CreateDto(string title = "Rod 1", string type = "Air rod", string? description = null,
        double heightM = 30) =>
        new LightningProtectorRecordDto { Title = title, Type = type, HeightM = heightM, Description = description! };

    [Fact]
    public void Create_ValidValues_StoresRecord()
    {
        var before = DateTime.UtcNow;

        var result = CreateRepository().Create(CreateDto(" Rod 1 ", "Air rod", "On the roof", 42.75));

        Assert.True(result.IsSuccess, result.Message);
        Assert.NotEqual(Guid.Empty, result.Result.Id);
        Assert.Equal("Rod 1", result.Result.Title);
        Assert.InRange(result.Result.CreatedAt, before, DateTime.UtcNow);

        var stored = Assert.Single(CreateRepository().GetAll().Result);
        Assert.Equal(result.Result.Id, stored.Id);
        Assert.Equal("Rod 1", stored.Title);
        Assert.Equal("Air rod", stored.Type);
        Assert.Equal(42.75, stored.HeightM);
        Assert.Equal("On the roof", stored.Description);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
        Assert.Equal(result.Result.CreatedAt, stored.CreatedAt);
    }

    [Fact]
    public void Create_InvalidValues_FailsWithoutStoring()
    {
        var repository = CreateRepository();

        var result = repository.Create(CreateDto(title: new string('a', LightningProtectorRecordService.MaxTitleLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Equal(0, repository.Count().Result);
    }

    [Fact]
    public void Create_NameOfAnotherRecord_StoresBoth()
    {
        var repository = CreateRepository();
        var first = repository.Create(CreateDto("Rod 1")).Result;

        var result = repository.Create(CreateDto("Rod 1", heightM: 40));

        Assert.True(result.IsSuccess, result.Message);
        Assert.NotEqual(first.Id, result.Result.Id);
        Assert.Equal(2, repository.GetAll().Result.Count(r => r.Title == "Rod 1"));
    }

    [Fact]
    public void Update_ExistingRecord_ChangesValuesKeepingIdAndCreationTime()
    {
        var repository = CreateRepository();
        var created = repository.Create(CreateDto(description: "Old")).Result;

        var result = repository.Update(created.Id, CreateDto("Mast 2", "Air mast", " ", 60));

        Assert.True(result.IsSuccess, result.Message);
        var stored = Assert.Single(repository.GetAll().Result);
        Assert.Equal(created.Id, stored.Id);
        Assert.Equal(created.CreatedAt, stored.CreatedAt);
        Assert.Equal("Mast 2", stored.Title);
        Assert.Equal("Air mast", stored.Type);
        Assert.Equal(60, stored.HeightM);
        Assert.Null(stored.Description);
    }

    [Fact]
    public void Update_InvalidValues_KeepsRecord()
    {
        var repository = CreateRepository();
        var created = repository.Create(CreateDto()).Result;

        var result = repository.Update(created.Id, CreateDto(type: "Air mast", heightM: 151));

        Assert.False(result.IsSuccess);
        var stored = Assert.Single(repository.GetAll().Result);
        Assert.Equal("Air rod", stored.Type);
        Assert.Equal(30, stored.HeightM);
    }

    [Fact]
    public void Update_UnknownId_Fails()
    {
        var result = CreateRepository().Update(Guid.NewGuid(), CreateDto());

        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public void Delete_ExistingRecord_RemovesOnlyIt()
    {
        var repository = CreateRepository();
        var first = repository.Create(CreateDto("Rod 1")).Result;
        var second = repository.Create(CreateDto("Rod 2")).Result;

        var result = repository.Delete(first.Id);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(second.Id, Assert.Single(repository.GetAll().Result).Id);
    }

    [Fact]
    public void Delete_UnknownId_Fails()
    {
        var result = CreateRepository().Delete(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public void GetAll_NewDatabase_ReturnsEmptyList()
    {
        var result = CreateRepository().GetAll();

        Assert.True(result.IsSuccess, result.Message);
        Assert.Empty(result.Result);
    }

    [Fact]
    public void GetAll_SeveralRecords_ReturnsThemInCreationOrder()
    {
        var repository = CreateRepository();
        repository.Create(CreateDto("B"));
        repository.Create(CreateDto("A"));
        repository.Create(CreateDto("C"));

        var result = repository.GetAll();

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(new[] { "B", "A", "C" }, result.Result.Select(r => r.Title));
    }

    [Fact]
    public void Count_ReturnsNumberOfRecords()
    {
        var repository = CreateRepository();
        Assert.Equal(0, repository.Count().Result);

        repository.Create(CreateDto("Rod 1"));
        repository.Create(CreateDto("Rod 2"));

        var result = repository.Count();

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(2, result.Result);
    }

    [Fact]
    public void Count_MissingFileNotToBeCreated_FailsWithoutCreatingIt()
    {
        var result = new LightningProtectorRecordRepository(DatabasePath, createIfMissing: false).Count();

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(DatabasePath));
    }

    [Fact]
    public void Update_RecordInUnversionedDatabase_ChangesItKeepingIdAndCreationTime()
    {
        // An unversioned file that already has the table and a row: upper-case id text, no user_version
        var id = Guid.NewGuid();
        Execute("CREATE TABLE \"lightning_protectors\" (\"id\" TEXT NOT NULL CONSTRAINT \"PK_lightning_protectors\" PRIMARY KEY, " +
                "\"name\" TEXT NOT NULL, \"type\" TEXT NOT NULL, \"height\" REAL NOT NULL, \"description\" TEXT NULL, \"created_at\" TEXT NOT NULL);" +
                $"INSERT INTO lightning_protectors VALUES ('{id.ToString().ToUpperInvariant()}', 'Rod 1', 'Air rod', 30, NULL, '2026-03-04 05:06:07.1234567');");
        var repository = CreateRepository();

        var result = repository.Update(id, CreateDto("Mast 2", "Air mast", heightM: 60));

        Assert.True(result.IsSuccess, result.Message);
        var stored = Assert.Single(repository.GetAll().Result);
        Assert.Equal(id, stored.Id);
        Assert.Equal("Mast 2", stored.Title);
        Assert.Equal(new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc).AddTicks(1234567), stored.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
        Assert.True(repository.Delete(id).IsSuccess);
    }

    [Fact]
    public void Count_FileWithOtherTablesOnly_FailsWithoutCreatingTable()
    {
        Execute("CREATE TABLE cables (id INTEGER PRIMARY KEY, name TEXT);");

        var result = CreateRepository().Count();

        Assert.False(result.IsSuccess);
        Assert.Contains("lightning_protectors", result.Message);
        Assert.False(CreateRepository().Create(CreateDto()).IsSuccess);
    }
}
