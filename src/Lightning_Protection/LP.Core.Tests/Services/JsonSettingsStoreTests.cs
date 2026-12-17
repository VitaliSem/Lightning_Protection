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

    // -------------------------------------------------------------------------
    // Building layers
    // -------------------------------------------------------------------------

    private static string LayersJson(string active, string inactive, string areas, string labels) =>
        "{ \"schemaVersion\": 1, \"building\": { \"activeProtectorsLayer\": \"" + active + "\", \"inactiveProtectorsLayer\": \"" + inactive
        + "\", \"protectionAreasLayer\": \"" + areas + "\", \"protectionAreaLabelsLayer\": \"" + labels + "\" } }";

    [Fact]
    public void Load_NoFiles_ReturnsTheDefaultLayers()
    {
        var result = CreateStore().Load().Result;

        Assert.Equal("LP_RODS", result.ActiveProtectorsLayer);
        Assert.Equal("LP_RODS_INACTIVE", result.InactiveProtectorsLayer);
        Assert.Equal("LP_ZONES", result.ProtectionAreasLayer);
        Assert.Equal("LP_ZONE_LABELS", result.ProtectionAreaLabelsLayer);
    }

    [Fact]
    public void Load_UserLayers_OverrideTheDefaultsFile()
    {
        WriteFile(_defaultsPath, LayersJson("D_RODS", "D_OFF", "D_ZONES", "D_LABELS"));
        WriteFile(_userPath, "{ \"building\": { \"protectionAreasLayer\": \"U_ZONES\" } }");

        var result = CreateStore().Load();

        Assert.Null(result.Message);
        Assert.Equal("D_RODS", result.Result.ActiveProtectorsLayer);
        Assert.Equal("D_OFF", result.Result.InactiveProtectorsLayer);
        Assert.Equal("U_ZONES", result.Result.ProtectionAreasLayer);
        Assert.Equal("D_LABELS", result.Result.ProtectionAreaLabelsLayer);
    }

    [Fact]
    public void Load_InvalidLayerName_KeepsThePreviousNameWithWarning()
    {
        WriteFile(_userPath, LayersJson("U_RODS", "U*OFF", "U_ZONES", "U_LABELS"));

        var result = CreateStore().Load();

        Assert.True(result.IsSuccess);
        Assert.Contains("U*OFF", result.Message);
        Assert.Equal("U_RODS", result.Result.ActiveProtectorsLayer);
        Assert.Equal("LP_RODS_INACTIVE", result.Result.InactiveProtectorsLayer);
    }

    [Fact]
    public void Load_RepeatedLayerName_IgnoresTheLayersOfThatFileWithWarning()
    {
        WriteFile(_userPath, LayersJson("SAME", "same", "U_ZONES", "U_LABELS"));

        var result = CreateStore().Load();

        Assert.NotNull(result.Message);
        Assert.Equal("LP_RODS", result.Result.ActiveProtectorsLayer);
        Assert.Equal("LP_ZONES", result.Result.ProtectionAreasLayer);
    }

    [Fact]
    public void Save_WritesTheBuildingSectionAndRoundTrips()
    {
        var store = CreateStore();
        var settings = ApplicationSettings.CreateDefault();
        settings.ActiveProtectorsLayer = "MY_RODS";
        settings.ProtectionAreaLabelsLayer = "MY LABELS";

        var saved = store.Save(settings);
        var loaded = store.Load().Result;

        Assert.True(saved.IsSuccess);
        Assert.Contains("\"building\"", File.ReadAllText(_userPath));
        Assert.Equal(settings, loaded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A/B")]
    [InlineData("0")]
    [InlineData("LP_ZONES")]
    public void Save_InvalidOrRepeatedLayerName_FailsAndWritesNothing(string name)
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.ActiveProtectorsLayer = name;

        var result = CreateStore().Save(settings);

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(_userPath));
    }

    // -------------------------------------------------------------------------
    // Protector block
    // -------------------------------------------------------------------------

    private static BlockSource ExternalSource() =>
        new BlockSource { DrawingPath = @"D:\Blocks\lp_symbols.dwg", BlockName = "LP_ROD_STD", Handle = "1F3A" };

    [Fact]
    public void Load_NoFiles_ReturnsTheDefaultBlockWithTheBuiltInLook()
    {
        var result = CreateStore().Load().Result;

        Assert.Equal("LP_ROD_DEFAULT", result.ProtectorBlockName);
        Assert.Null(result.BlockSource);
    }

    [Fact]
    public void Load_UserBlock_OverridesTheDefaultsFile()
    {
        WriteFile(_defaultsPath, "{ \"building\": { \"protectorBlockName\": \"D_BLOCK\" } }");
        WriteFile(_userPath, "{ \"building\": { \"protectorBlockName\": \"U_BLOCK\", \"blockSource\": "
            + "{ \"drawingPath\": \"D:\\\\Blocks\\\\lp_symbols.dwg\", \"blockName\": \"LP_ROD_STD\", \"handle\": \"1F3A\" } } }");

        var result = CreateStore().Load();

        Assert.Null(result.Message);
        Assert.Equal("U_BLOCK", result.Result.ProtectorBlockName);
        Assert.Equal(ExternalSource(), result.Result.BlockSource);
    }

    [Fact]
    public void Load_InvalidBlockNameOrSource_KeepsThePreviousValuesWithWarnings()
    {
        WriteFile(_userPath, "{ \"building\": { \"protectorBlockName\": \"*U1\", \"blockSource\": "
            + "{ \"drawingPath\": \"lp_symbols.dwg\", \"blockName\": \"LP_ROD_STD\", \"handle\": \"1F3A\" } } }");

        var result = CreateStore().Load();

        Assert.True(result.IsSuccess);
        Assert.Contains("*U1", result.Message);
        Assert.Contains("lp_symbols.dwg", result.Message);
        Assert.Equal("LP_ROD_DEFAULT", result.Result.ProtectorBlockName);
        Assert.Null(result.Result.BlockSource);
    }

    [Fact]
    public void Save_WritesTheBlockAndRoundTrips()
    {
        var store = CreateStore();
        var settings = ApplicationSettings.CreateDefault();
        settings.ProtectorBlockName = "MY_PROTECTOR";
        settings.BlockSource = ExternalSource();

        var saved = store.Save(settings);
        var loaded = store.Load().Result;

        Assert.True(saved.IsSuccess);
        Assert.Contains("\"blockSource\"", File.ReadAllText(_userPath));
        Assert.Equal(settings, loaded);
    }

    [Fact]
    public void Save_BuiltInLook_WritesNoSource()
    {
        CreateStore().Save(ApplicationSettings.CreateDefault());

        Assert.DoesNotContain("blockSource", File.ReadAllText(_userPath));
    }

    [Fact]
    public void Save_InvalidBlockName_FailsAndWritesNothing()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.ProtectorBlockName = "A|B";

        var result = CreateStore().Save(settings);

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(_userPath));
    }

    [Fact]
    public void Save_InvalidBlockSource_FailsAndWritesNothing()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.BlockSource = new BlockSource { DrawingPath = @"D:\Blocks\a.dwg", BlockName = "A", Handle = "no" };

        var result = CreateStore().Save(settings);

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(_userPath));
    }

    [Fact]
    public void Settings_DifferentBlockNameOrSource_AreNotEqual_AndCloneCopiesTheSource()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.BlockSource = ExternalSource();

        var clone = settings.Clone();
        clone.BlockSource.Handle = "2A";

        var renamed = settings.Clone();
        renamed.ProtectorBlockName = "OTHER";

        Assert.Equal("1F3A", settings.BlockSource.Handle);
        Assert.NotEqual(settings, clone);
        Assert.NotEqual(settings, renamed);
        Assert.Equal(settings, settings.Clone());
        Assert.Equal(settings.GetHashCode(), settings.Clone().GetHashCode());
    }

    // -------------------------------------------------------------------------
    // Database
    // -------------------------------------------------------------------------

    private static string DatabaseJson(string path) =>
        "{ \"schemaVersion\": 1, \"database\": { \"path\": \"" + path.Replace(@"\", @"\\") + "\" } }";

    [Fact]
    public void Load_NoDatabaseSection_HasNoDatabasePath()
    {
        WriteFile(_userPath, LanguageJson("en-US"));

        var result = CreateStore().Load();

        Assert.Null(result.Result.DatabasePath);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Load_UserDatabasePath_OverridesTheDefaultsFile()
    {
        WriteFile(_defaultsPath, DatabaseJson(@"C:\Shared\catalog.db"));
        WriteFile(_userPath, DatabaseJson(@"D:\Projects\LP\rods_catalog.sqlite"));

        var result = CreateStore().Load();

        Assert.Equal(@"D:\Projects\LP\rods_catalog.sqlite", result.Result.DatabasePath);
    }

    [Theory]
    [InlineData(@"rods_catalog.sqlite")]
    [InlineData(@"D:\Projects\LP\rods_catalog.json")]
    public void Load_InvalidDatabasePath_KeepsThePreviousPathWithWarning(string path)
    {
        WriteFile(_defaultsPath, DatabaseJson(@"C:\Shared\catalog.db"));
        WriteFile(_userPath, DatabaseJson(path));

        var result = CreateStore().Load();

        Assert.True(result.IsSuccess);
        Assert.Equal(@"C:\Shared\catalog.db", result.Result.DatabasePath);
        Assert.Contains("invalid database path", result.Message);
    }

    [Fact]
    public void Save_DatabasePath_WritesTheDatabaseSectionAndRoundTrips()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.DatabasePath = @"D:\Projects\LP\rods_catalog.db";

        var saved = CreateStore().Save(settings);

        Assert.True(saved.IsSuccess, saved.Message);
        Assert.Contains("\"database\"", File.ReadAllText(_userPath));
        Assert.Equal(@"D:\Projects\LP\rods_catalog.db", CreateStore().Load().Result.DatabasePath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Save_NoDatabasePath_WritesNoDatabaseSection(string path)
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.DatabasePath = path;

        var saved = CreateStore().Save(settings);

        Assert.True(saved.IsSuccess, saved.Message);
        Assert.Null(saved.Result.DatabasePath);
        Assert.DoesNotContain("\"database\"", File.ReadAllText(_userPath));
    }

    [Fact]
    public void Save_InvalidDatabasePath_FailsAndWritesNothing()
    {
        var settings = ApplicationSettings.CreateDefault();
        settings.DatabasePath = @"D:\Projects\LP\rods_catalog.xml";

        var result = CreateStore().Save(settings);

        Assert.False(result.IsSuccess);
        Assert.False(File.Exists(_userPath));
    }

    [Fact]
    public void GetDefaultsPath_IsResourcesFolderNextToAssemblyFolder()
    {
        var path = JsonSettingsStore.GetDefaultsPath(Path.Combine(_folder, "Contents", "net8"));

        Assert.Equal(Path.Combine(_folder, "Contents", "Resources", "defaults.json"), path);
    }
}
