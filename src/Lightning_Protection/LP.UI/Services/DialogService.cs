using System.Windows;
using LP.UI.Views;
using LP.UI.ViewModels;

namespace LP.UI.Services;

public class DialogService(Window owner) : IDialogService
{
    private readonly Window _owner = owner ?? throw new ArgumentNullException(nameof(owner));

    /// <summary>
    /// Shows the add or edit dialog modally. Picking the position (add only) closes the dialog and hides the owner window,
    /// so the drawing is free for the pick, then reopens the dialog with the entered values.
    /// </summary>
    public bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel)
    {
        while (true)
        {
            var dialog = new LightningProtectorDialog(viewModel) { Owner = _owner };

            if (dialog.ShowDialog() == true)
                return true;

            if (!viewModel.IsPickRequested)
                return false;

            _owner.Hide();

            try
            {
                viewModel.PickPosition();
            }
            finally
            {
                _owner.Show();
                _owner.Activate();
            }
        }
    }

    public bool ConfirmDelete(DeleteConfirmationViewModel viewModel) =>
        new DeleteConfirmationDialog(viewModel) { Owner = _owner }.ShowDialog() == true;
}
