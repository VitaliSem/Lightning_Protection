using System.Windows;
using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.Views.Dialogs;

public partial class DeleteAreasConfirmationDialog : Window
{
    public DeleteAreasConfirmationDialog(DeleteAreasConfirmationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        EventHandler<bool> close = (_, result) => DialogResult = result;
        viewModel.CloseRequested += close;
        Closed += (_, _) => viewModel.CloseRequested -= close;
    }
}
