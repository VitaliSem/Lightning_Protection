using System.Windows;
using System.Windows.Data;
using LP.Core.Interfaces;
using LP.UI.Services;
using LP.UI.ViewModels;

namespace LP.UI;

public partial class MainWindow : Window
{
    public MainWindow(ILightningProtectorRepository repository, IProtectionAreaRepository areaRepository)
    {
        MainViewModel viewModel;
        InitializeComponent();
        DataContext = viewModel = new MainViewModel(repository, areaRepository, new DialogService(this));

        // Sidebar sections: the group header draws the separator and the caption of a section.
        CollectionViewSource.GetDefaultView(viewModel.Pages).GroupDescriptions
            .Add(new PropertyGroupDescription(nameof(PageViewModel.Section)));

        // The source can change while the window is inactive (drawing edited or switched in AutoCAD).
        Activated += (_, _) => viewModel.Refresh();
    }
}
