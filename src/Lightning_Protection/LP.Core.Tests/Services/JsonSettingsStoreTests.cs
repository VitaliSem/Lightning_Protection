using LP.Core.Models.Settings;
using LP.Core.Services;

namespace LP.Core.Tests.Services;

public class JsonSettingsStoreTests : IDisposable
{
    private readonly string _folder;
    private readonly string _defaultsPath;
    private readonly string _userPath;

    public JsonSettingsStoreTests()
    {
        _folder = Path.Combine(Path.GetTempPath(), "LP.Core.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _defaultsPath = Path.Combine(_folder, "Resources", "defaults.json");
        _userPath = Path.Combine(_folder, "User", "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private JsonSettingsStore CreateStore() => new JsonSettingsStore(_defaultsPath, _userPath);

    private static void WriteFile(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string LanguageJson(string language) =>
        "{ \"schemaVersion\": 1, \"general\": { \"language\": \"" + language + "\" } }";

    // -------------------------------------------------------------------------
    // Load
    // -------------------------------------------------------------------------

    [Fact]
    public void Load_NoFiles_ReturnsClassDefaults()
    {
        var result = CreateStore().Load();

        Assert.True(result.IsSuccess);
        Assert.Equal(LanguageOption.RussianCode, result.Result.Language);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Load_DefaultsFile_OverridesClassDefaults()
    {
        WriteFile(_defaultsPath, LanguageJson("en-US"));

        var result = CreateStore().Load();

        Assert.Equal(LanguageOption.EnglishCode, result.Result.Language);
    }

    [Fact]
    public void Load_UserFile_OverridesDefaultsFile()
    {
        WriteFile(_defaultsPath, LanguageJson("en-US"));
        WriteFile(_userPath, LanguageJson("ru-RU"));

        var result = CreateStore().Load();

        Assert.Equal(LanguageOption.RussianCode, result.Result.Language);
    }

    [Fact]
    public void Load_UserFileWithoutLanguage_KeepsDefaults()
    {
        WriteFile(_defaultsPath, LanguageJson("en-US"));
        WriteFile(_userPath, "{ \"schemaVersion\": 1 }");

        var result = CreateStore().Load();

        Assert.Equal(LanguageOption.EnglishCode, result.Result.Language);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Load_LanguageInOtherCase_IsNormalized()
    {
        WriteFile(_userPath, LanguageJson("EN-us"));

        var result = CreateStore().Load();

        Assert.Equal(LanguageOption.EnglishCode, result.Result.Language);
    }

    [Fact]
    public void Load_InvalidUserJson_FallsBackWithWarningAndKeepsFile()
    {
        WriteFile(_defaultsPath, LanguageJson("en-US"));
        WriteFile(_userPath, "{ not json");

        var result = CreateStore().Load();

        Assert.True(result.IsSuccess);
        Assert.Equal(LanguageOption.EnglishCode, result.Result.Language);
        Assert.Contains("could not be read", result.Message);
        Assert.Equal("{ not json", File.ReadAllText(_userPath));
    }

    [Fact]
    public void Load_UnsupportedLanguage_FallsBackWithWarning()
    {
        WriteFile(_userPath, LanguageJson("be-BY"));

        var result = CreateStore().Load();

        Assert.Equal(LanguageOption.RussianCode, result.Result.Language);
        Assert.Contains("be-BY", result.Message);
    }

    [Fact]
    public void Load_SeveralWarnings_AreOnSeparateLines()
    {
        WriteFile(_defaultsPath, "garbage");
        WriteFile(_userPath, LanguageJson("be-BY"));

        var result = CreateStore().Load();

        var lines = result.Message.Split('\n');
        Assert.Equal(2, lines.Length);
        Assert.Contains("could not be read", lines[0]);
        Assert.Contains("be-BY", lines[1]);
    }

    [Fact]
    public void LoadDefaults_IgnoresUserFile()
    {
        WriteFile(_defaultsPath, LanguageJson("en-US"));
        WriteFile(_userPath, LanguageJson("ru-RU"));

        var result = CreateStore().LoadDefaults();

        Assert.Equal(LanguageOption.EnglishCode, result.Result.Language);
    }

    [Fact]
    public void LoadDefaults_InvalidDefaultsFile_ReturnsClassDefaultsWithWarning()
    {
        WriteFile(_defaultsPath, "garbage");

        var result = CreateStore().LoadDefaults();

        Assert.Equal(LanguageOption.RussianCode, result.Result.Language);
        Assert.NotNull(result.Message);
    }

    // -------------------------------------------------------------------------
    // Save
    // -------------------------------------------------------------------------

    [Fact]
    public void Save_CreatesFolderAndRoundTrips()
    {
        var store = CreateStore();

        var saved = store.Save(new ApplicationSettings { Language = "en-US" });
        var loaded = store.Load();

        Assert.True(saved.IsSuccess);
        Assert.True(File.Exists(_userPath));
        Assert.Equal(LanguageOption.EnglishCode, loaded.Result.Language);
        Assert.Null(loaded.Message);
    }

    [Fact]
    public void Save_OverwritesExistingFile()
    {
        var store = CreateStore();
        store.Save(new ApplicationSettings { Language = "en-US" });

        store.Save(new ApplicationSettings { Language = "ru-RU" });

        Assert.Equal(LanguageOption.RussianCode, store.Load().Result.Language);
        Assert.False(File.Exists(_userPath + ".tmp"));
        Assert.False(File.Exists(_userPath + ".bak"));
    }

    [Fact]
    public void Save_UnsupportedLanguage_FailsAndWritesNothing()
    {
        var result = CreateStore().Save(new ApplicationSettings { Language = "de-DE" });

        Assert.False(result.IsSuccess);
        Assert.Contains("de-DE", result.Message);
        Assert.False(File.Exists(_userPath));
    }

    [Fact]
    public void Save_CorruptUserFile_IsBackedUp()
    {
        WriteFile(_userPath, "{ not json");

        var result = CreateStore().Save(new ApplicationSettings { Language = "en-US" });

        Assert.True(result.IsSuccess);
        Assert.Equal("{ not json", File.ReadAllText(_userPath + ".bak"));
        Assert.Equal(LanguageOption.EnglishCode, CreateStore().Load().Result.Language);
    }

    [Fact]
    public void Save_WritesSectionedJson()
    {
        CreateStore().Save(new ApplicationSettings { Language = "en-US" });

        var text = File.ReadAllText(_userPath);

        Assert.Contains("\"schemaVersion\"", text);
        Assert.Contains("\"general\"", text);
        Assert.Contains("\"language\": \"en-US\"", text);
    }

    [Fact]
    public void GetDefaultsPath_IsResourcesFolderNextToAssemblyFolder()
    {
        var path = JsonSettingsStore.GetDefaultsPath(Path.Combine(_folder, "Contents", "net8"));

        Assert.Equal(Path.Combine(_folder, "Contents", "Resources", "defaults.json"), path);
    }
}
