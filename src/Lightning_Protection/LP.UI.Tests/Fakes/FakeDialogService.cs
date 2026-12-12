using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;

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

    public Func<DeleteAreasConfirmationViewModel, bool> OnConfirmDeleteAreas { get; set; } = _ => false;

    public List<DeleteAreasConfirmationViewModel> AreaDeleteConfirmations { get; } = [];

    public bool ConfirmDeleteAreas(DeleteAreasConfirmationViewModel viewModel)
    {
        AreaDeleteConfirmations.Add(viewModel);
        return OnConfirmDeleteAreas(viewModel);
    }

    public int PickOnDrawingCount { get; private set; }

    public void PickOnDrawing(Action pick)
    {
        PickOnDrawingCount++;
        pick();
    }

    public Func<string, string?> OnAskArchiveSavePath { get; set; } = _ => null;

    public List<string> SuggestedArchiveNames { get; } = [];

    public string? AskArchiveSavePath(string suggestedFileName)
    {
        SuggestedArchiveNames.Add(suggestedFileName);
        return OnAskArchiveSavePath(suggestedFileName);
    }

    public Func<string, string?> OnAskDatabaseOpenPath { get; set; } = _ => null;

    public List<string> DatabaseOpenPaths { get; } = [];

    public string? AskDatabaseOpenPath(string currentPath)
    {
        DatabaseOpenPaths.Add(currentPath);
        return OnAskDatabaseOpenPath(currentPath);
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
