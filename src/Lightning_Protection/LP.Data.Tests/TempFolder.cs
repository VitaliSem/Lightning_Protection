using Microsoft.Data.Sqlite;

namespace LP.Data.Tests;

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LP.Data.Tests", Guid.NewGuid().ToString("N"));

    public TempFolder()
    {
        Directory.CreateDirectory(Path);
    }

    public void Dispose()
    {
        // Pooled SQLite connections keep the database file open, which would block the delete
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(Path))
            Directory.Delete(Path, true);
    }
}
