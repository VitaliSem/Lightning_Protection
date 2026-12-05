using System.Windows;
using LP.UI.App.Services;

namespace LP.UI.App;

// Standalone host: runs the window without AutoCAD.
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var protectors = new InMemoryLightningProtectorRepository();
        var window = new MainWindow(protectors, new InMemoryProtectionAreaRepository(protectors));
        MainWindow = window;
        window.Show();
    }
}
