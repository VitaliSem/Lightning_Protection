using System.Windows;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.Views.Dialogs;

public partial class LightningProtectorDialog : Window
{
    public LightningProtectorDialog(LightningProtectorDialogViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        EventHandler<bool> close = (_, result) => DialogResult = result;
        viewModel.CloseRequested += close;
        Closed += (_, _) => viewModel.CloseRequested -= close;
    }
}
