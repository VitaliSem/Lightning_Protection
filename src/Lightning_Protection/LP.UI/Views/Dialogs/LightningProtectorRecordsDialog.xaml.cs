using System.Windows;
using LP.UI.ViewModels.Settings;

namespace LP.UI.Views.Dialogs;

public partial class LightningProtectorRecordsDialog : Window
{
    public LightningProtectorRecordsDialog(LightningProtectorRecordsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
