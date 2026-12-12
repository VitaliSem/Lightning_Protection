using LP.Core.Helpers;
using LP.Core.Models.Settings;
using LP.Core.Services;

namespace LP.Core.Tests.Helpers;

public class DatabasePathHelperTests
{
    [Fact]
    public void GetUserDatabasePath_IsInDataFolderUnderLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var path = DatabasePathHelper.GetUserDatabasePath();

        Assert.Equal(
            Path.Combine(localAppData, "Autodesk", "ApplicationPlugins", "LightningProtection", "Data", "lightning-protection.sqlite"),
            path);
    }

    [Fact]
    public void GetUserDatabasePath_IsApartFromUserSettingsFolder()
    {
        var databaseFolder = Path.GetDirectoryName(DatabasePathHelper.GetUserDatabasePath());
        var settingsFolder = Path.GetDirectoryName(JsonSettingsStore.GetUserSettingsPath());

        Assert.NotEqual(settingsFolder, databaseFolder);
        Assert.DoesNotContain(".bundle", databaseFolder);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Resolve_NoDatabasePath_IsTheUserDatabase(string path)
    {
        var settings = new ApplicationSettings { DatabasePath = path };

        Assert.Equal(DatabasePathHelper.GetUserDatabasePath(), DatabasePathHelper.Resolve(settings));
    }

    [Fact]
    public void Resolve_DatabasePath_IsThatPath()
    {
        var settings = new ApplicationSettings { DatabasePath = @"D:\Projects\LP\rods_catalog.sqlite" };

        Assert.Equal(@"D:\Projects\LP\rods_catalog.sqlite", DatabasePathHelper.Resolve(settings));
    }

    [Fact]
    public void IsUserDatabasePath_IgnoresCase()
    {
        Assert.True(DatabasePathHelper.IsUserDatabasePath(DatabasePathHelper.GetUserDatabasePath().ToUpperInvariant()));
        Assert.False(DatabasePathHelper.IsUserDatabasePath(@"D:\Projects\LP\rods_catalog.sqlite"));
    }

    [Theory]
    [InlineData(@"D:\Projects\LP\rods_catalog.sqlite")]
    [InlineData(@"D:\Projects\LP\rods_catalog.DB")]
    [InlineData(@"\\server\share\catalog.db")]
    public void Validate_FullSqlitePath_Succeeds(string path)
    {
        var result = DatabasePathHelper.Validate(path);

        Assert.True(result.IsSuccess, result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData(@"rods_catalog.sqlite")]
    [InlineData(@"D:\Projects\LP\rods_catalog.json")]
    [InlineData(@"D:\Projects\LP\rods_catalog")]
    public void Validate_NotAFullSqlitePath_Fails(string path)
    {
        var result = DatabasePathHelper.Validate(path);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrEmpty(result.Message));
    }

    [Fact]
    public void Equals_ComparesTheDatabasePathIgnoringCase()
    {
        var first = new ApplicationSettings { DatabasePath = @"D:\LP\catalog.db" };

        Assert.Equal(first, new ApplicationSettings { DatabasePath = @"d:\lp\CATALOG.db" });
        Assert.Equal(first.GetHashCode(), new ApplicationSettings { DatabasePath = @"d:\lp\CATALOG.db" }.GetHashCode());
        Assert.NotEqual(first, new ApplicationSettings());
    }
}
