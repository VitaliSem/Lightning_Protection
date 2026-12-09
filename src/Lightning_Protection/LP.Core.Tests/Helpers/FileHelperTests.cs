using System.Runtime.Serialization;
using LP.Core.Helpers;

namespace LP.Core.Tests.Helpers;

public class FileHelperTests : IDisposable
{
    [DataContract]
    public class SampleDto
    {
        [DataMember(Name = "name", EmitDefaultValue = false)]
        public string? Name { get; set; }
    }

    private readonly string _folder;
    private readonly string _path;

    public FileHelperTests()
    {
        _folder = Path.Combine(Path.GetTempPath(), "LP.Core.Tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_folder, "Sub", "sample.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private void WriteRaw(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, text);
    }

    // -------------------------------------------------------------------------
    // TryReadJson
    // -------------------------------------------------------------------------

    [Fact]
    public void TryReadJson_ValidFile_ReturnsTheObject()
    {
        WriteRaw("{ \"name\": \"MP-1\" }");

        var read = FileHelper.TryReadJson<SampleDto>(_path, out var dto, out var error);

        Assert.True(read);
        Assert.Equal("MP-1", dto.Name);
        Assert.Null(error);
    }

    [Fact]
    public void TryReadJson_InvalidJson_ReturnsFalseWithTheReason()
    {
        WriteRaw("{ not json");

        var read = FileHelper.TryReadJson<SampleDto>(_path, out var dto, out var error);

        Assert.False(read);
        Assert.Null(dto);
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void TryReadJson_MissingFile_ReturnsFalse()
    {
        var read = FileHelper.TryReadJson<SampleDto>(_path, out _, out var error);

        Assert.False(read);
        Assert.False(string.IsNullOrEmpty(error));
    }

    // -------------------------------------------------------------------------
    // WriteJson
    // -------------------------------------------------------------------------

    [Fact]
    public void WriteJson_CreatesTheFolderAndRoundTrips()
    {
        FileHelper.WriteJson(_path, new SampleDto { Name = "MP-2" });

        Assert.True(FileHelper.TryReadJson<SampleDto>(_path, out var dto, out _));
        Assert.Equal("MP-2", dto.Name);
        Assert.False(File.Exists(_path + ".tmp"));
    }

    [Fact]
    public void WriteJson_ReadableFile_IsReplacedWithoutBackup()
    {
        FileHelper.WriteJson(_path, new SampleDto { Name = "old" });

        FileHelper.WriteJson(_path, new SampleDto { Name = "new" });

        Assert.True(FileHelper.TryReadJson<SampleDto>(_path, out var dto, out _));
        Assert.Equal("new", dto.Name);
        Assert.False(File.Exists(_path + ".bak"));
    }

    [Fact]
    public void WriteJson_UnreadableFile_IsKeptAsBackup()
    {
        WriteRaw("{ not json");

        FileHelper.WriteJson(_path, new SampleDto { Name = "new" });

        Assert.Equal("{ not json", File.ReadAllText(_path + ".bak"));
        Assert.True(FileHelper.TryReadJson<SampleDto>(_path, out var dto, out _));
        Assert.Equal("new", dto.Name);
    }

    [Fact]
    public void SerializeJson_IsIndented()
    {
        var text = FileHelper.SerializeJson(new SampleDto { Name = "MP-3" });

        Assert.Contains("\"name\": \"MP-3\"", text);
        Assert.Contains("\n", text);
    }
}
