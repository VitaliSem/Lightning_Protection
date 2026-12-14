using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using LP.Core.Interfaces;
using LP.UI.Localization;
using LP.UI.Services;
using LP.UI.ViewModels;

namespace LP.UI;

public partial class MainWindow : Window
{
    public MainWindow(ILightningProtectorRepository repository, IProtectionAreaRepository areaRepository,
        IDrawingSettingsRepository drawingSettings, ISettingsStore settingsStore, IDatabaseConnection database,
        ILightningProtectorRecordRepositoryFactory records)
    {
        var viewModel = new MainViewModel(repository, areaRepository, new DialogService(this), drawingSettings, settingsStore,
            database, records, Localizer.Instance);
        InitializeComponent();
        DataContext = viewModel;

        // Sidebar sections: the group header draws the separator and the caption of a section.
        CollectionViewSource.GetDefaultView(viewModel.Pages).GroupDescriptions
            .Add(new PropertyGroupDescription(nameof(PageViewModel.Section)));

        // The source can change while the window is inactive (drawing edited or switched in AutoCAD). Refreshed after the
        // activation, not inside it: the refresh (drawing lock, database check) can wait in a loop that discards the queued
        // restore of a minimized window with a beep, so the window would stay minimized.
        Activated += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(viewModel.Refresh));
    }
}
