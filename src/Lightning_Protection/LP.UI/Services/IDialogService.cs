using LP.UI.ViewModels;

namespace LP.UI.Services;

/// <summary>Opens the modal dialogs of the window; replaced by a fake in the view model tests.</summary>
public interface IDialogService
{
    /// <summary>Shows the add or edit dialog; returns true when the lightning protector was added or updated.</summary>
    bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel);

    /// <summary>Asks to confirm the deletion of a lightning protector; returns true when it is confirmed.</summary>
    bool ConfirmDelete(DeleteConfirmationViewModel viewModel);
}
