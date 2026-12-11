using LP.Core.Helpers;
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
}
