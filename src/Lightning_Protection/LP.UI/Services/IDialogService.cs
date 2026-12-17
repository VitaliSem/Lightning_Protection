using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.Settings;

namespace LP.UI.Services;

/// <summary>Opens the modal dialogs of the window; replaced by a fake in the view model tests.</summary>
public interface IDialogService
{
    /// <summary>Shows the add or edit dialog; returns true when the lightning protector was added or updated.</summary>
    bool ShowLightningProtectorDialog(LightningProtectorDialogViewModel viewModel);

    /// <summary>Asks to confirm the deletion of a lightning protector; returns true when it is confirmed.</summary>
    bool ConfirmDelete(DeleteConfirmationViewModel viewModel);

    /// <summary>Asks to confirm the deletion of the selected protection areas; returns true when it is confirmed.</summary>
    bool ConfirmDeleteAreas(DeleteAreasConfirmationViewModel viewModel);

    /// <summary>Runs a pick on the drawing with the window hidden, so the drawing is free for the pick.</summary>
    void PickOnDrawing(Action pick);

    /// <summary>Asks where to save a zip archive; returns the chosen path, or null when the user cancels.</summary>
    string? AskArchiveSavePath(string suggestedFileName);

    /// <summary>Asks for an existing SQLite database file; returns the chosen path, or null when the user cancels.</summary>
    string? AskDatabaseOpenPath(string currentPath);

    /// <summary>Asks for an existing drawing file; returns the chosen path, or null when the user cancels.</summary>
    string? AskDrawingOpenPath(string currentPath);

    /// <summary>
    /// Shows the catalog of the database records; when the user chooses to insert, places the protectors on the drawing
    /// with the window hidden. Returns true when the placement ran.
    /// </summary>
    bool ShowLightningProtectorCatalog(LightningProtectorCatalogViewModel viewModel);

    /// <summary>Shows the lightning protector records of the database file until the user closes it.</summary>
    void ShowLightningProtectorRecords(LightningProtectorRecordsViewModel viewModel);
}
