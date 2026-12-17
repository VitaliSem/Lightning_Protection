using System.IO;
using System.Windows;
using LP.UI.Resources;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.Settings;
using LP.UI.Views.Dialogs;
using Microsoft.Win32;

namespace LP.UI.Services;

public class DialogService(Window owner) : IDialogService
{
    private readonly Window _owner = owner ?? throw new ArgumentNullException(nameof(owner));

    /// <summary>
    /// Shows the add or edit dialog modally. Picking the position (add only) closes the dialog and hides the owner window,
    /// so the drawing is free for the pick, then reopens the dialog with the entered values.
    /// </summary>
    public bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel) =>
        ShowWithPick(() => new LightningProtectorDialog(viewModel), () => viewModel.IsPickRequested, viewModel.PickPosition);

    public bool ConfirmDelete(DeleteConfirmationViewModel viewModel) =>
        new DeleteConfirmationDialog(viewModel) { Owner = _owner }.ShowDialog() == true;

    public bool ConfirmDeleteAreas(DeleteAreasConfirmationViewModel viewModel) =>
        new DeleteAreasConfirmationDialog(viewModel) { Owner = _owner }.ShowDialog() == true;

    public bool ShowLightningProtectorCatalog(LightningProtectorCatalogViewModel viewModel)
    {
        if (new LightningProtectorCatalogDialog(viewModel) { Owner = _owner }.ShowDialog() != true)
            return false;

        PickOnDrawing(viewModel.Insert);
        return true;
    }

    public void ShowLightningProtectorRecords(LightningProtectorRecordsViewModel viewModel) =>
        new LightningProtectorRecordsDialog(viewModel) { Owner = _owner }.ShowDialog();

    public void PickOnDrawing(Action pick)
    {
        _owner.Hide();

        try
        {
            pick();
        }
        finally
        {
            _owner.Show();
            _owner.Activate();
        }
    }

    public string? AskArchiveSavePath(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            FileName = suggestedFileName,
            DefaultExt = ".zip",
            Filter = Strings.Method_DocumentationFilter,
            AddExtension = true,
            OverwritePrompt = true
        };

        return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
    }

    public string? AskDatabaseOpenPath(string currentPath) => AskOpenPath(currentPath, Strings.Settings_DatabaseFilter);

    public string? AskDrawingOpenPath(string currentPath) => AskOpenPath(currentPath, Strings.Settings_ProtectorBlockDrawingFilter);

    private string? AskOpenPath(string currentPath, string filter)
    {
        var folder = string.IsNullOrEmpty(currentPath) ? null : Path.GetDirectoryName(currentPath);

        var dialog = new OpenFileDialog
        {
            FileName = string.IsNullOrEmpty(currentPath) ? "" : Path.GetFileName(currentPath),
            InitialDirectory = Directory.Exists(folder) ? folder : "",
            Filter = filter,
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
    }

    /// <summary>
    /// Shows a dialog modally; when it closes to pick on the drawing, runs the pick with the owner window hidden and reopens
    /// the dialog. Returns true when the dialog is confirmed.
    /// </summary>
    private bool ShowWithPick(Func<Window> createDialog, Func<bool> isPickRequested, Action pick)
    {
        while (true)
        {
            var dialog = createDialog();
            dialog.Owner = _owner;

            if (dialog.ShowDialog() == true)
                return true;

            if (!isPickRequested())
                return false;

            PickOnDrawing(pick);
        }
    }
}
