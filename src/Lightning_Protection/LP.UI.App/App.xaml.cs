using System.Windows;
using LP.Core.Services;
using LP.Data;
using LP.Data.Repositories;
using LP.UI.App.Services;

namespace LP.UI.App;

// Standalone host: runs the window without AutoCAD.
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var protectors = new InMemoryLightningProtectorRepository();
        var areas = new InMemoryProtectionAreaRepository(protectors);
        protectors.RemoveAreas = areas.RemoveByProtector;

        var settings = new JsonSettingsStore(System.IO.Path.Combine(AppContext.BaseDirectory, "defaults.json"), JsonSettingsStore.GetUserSettingsPath());

        var database = new SqliteDatabaseFileConnection();
        var records = new LightningProtectorRecordRepositoryFactory();

        var window = new MainWindow(protectors, areas, new InMemoryDrawingSettingsRepository(), settings, database, records);
        MainWindow = window;
        window.Show();
    }
}
