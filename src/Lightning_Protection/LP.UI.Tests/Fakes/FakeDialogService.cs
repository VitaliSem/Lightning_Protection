using LP.UI.Services;
using LP.UI.ViewModels;

namespace LP.UI.Tests.Fakes;

internal class FakeDialogService : IDialogService
{
    public Func<LightningProtectorDialogViewModel, bool> OnShow { get; set; } = _ => false;

    public List<LightningProtectorDialogViewModel> Dialogs { get; } = [];

    public bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel)
    {
        Dialogs.Add(viewModel);
        return OnShow(viewModel);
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
