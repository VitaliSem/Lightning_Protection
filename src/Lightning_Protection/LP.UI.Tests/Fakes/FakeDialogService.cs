using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.Tests.Fakes;

internal class FakeDialogService : IDialogService
{
    public Func<LightningProtectorDialogViewModel, bool> OnShow { get; set; } = _ => false;

    public List<LightningProtectorDialogViewModel> Dialogs { get; } = [];

    public Func<DeleteConfirmationViewModel, bool> OnConfirmDelete { get; set; } = _ => false;

    public List<DeleteConfirmationViewModel> DeleteConfirmations { get; } = [];

    public bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel)
    {
        Dialogs.Add(viewModel);
        return OnShow(viewModel);
    }

    public bool ConfirmDelete(DeleteConfirmationViewModel viewModel)
    {
        DeleteConfirmations.Add(viewModel);
        return OnConfirmDelete(viewModel);
    }

    public int PickOnDrawingCount { get; private set; }

    public void PickOnDrawing(Action pick)
    {
        PickOnDrawingCount++;
        pick();
    }

    public static bool FillAndConfirm(LightningProtectorDialogViewModel dialog)
    {
        var closed = false;
        dialog.CloseRequested += (_, result) => closed = result;

        dialog.HeightText = "25";
        dialog.XText = "10";
        dialog.YText = "20";
        dialog.ConfirmCommand.Execute(null);

        return closed;
    }
}
