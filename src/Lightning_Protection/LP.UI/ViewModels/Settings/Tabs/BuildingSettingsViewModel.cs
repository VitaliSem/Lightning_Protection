using System.Globalization;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;

namespace LP.UI.ViewModels.Settings.Tabs;

/// <summary>
/// The Building tab: the layer names of the application settings that new lightning protectors and protection areas
/// are drawn on. A changed name also renames the drawing layer that holds protectors or areas of its kind.
/// </summary>
public class BuildingSettingsViewModel : ObservableObject
{
    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly Action _changed;

    public BuildingSettingsViewModel(IDrawingSettingsRepository drawingSettings, Action changed)
    {
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _changed = changed;

        ActiveProtectorsLayer = new LayerNameFieldViewModel(BuildingLayer.ActiveProtectors, OnLayerNameChanged);
        InactiveProtectorsLayer = new LayerNameFieldViewModel(BuildingLayer.InactiveProtectors, OnLayerNameChanged);
        ProtectionAreasLayer = new LayerNameFieldViewModel(BuildingLayer.ProtectionAreas, OnLayerNameChanged);
        ProtectionAreaLabelsLayer = new LayerNameFieldViewModel(BuildingLayer.ProtectionAreaLabels, OnLayerNameChanged);
        LayerFields = [ActiveProtectorsLayer, InactiveProtectorsLayer, ProtectionAreasLayer, ProtectionAreaLabelsLayer];
    }

    // The layer names, in the order of the tab's grid.
    public LayerNameFieldViewModel ActiveProtectorsLayer { get; }

    public LayerNameFieldViewModel InactiveProtectorsLayer { get; }

    public LayerNameFieldViewModel ProtectionAreasLayer { get; }

    public LayerNameFieldViewModel ProtectionAreaLabelsLayer { get; }

    public IReadOnlyList<LayerNameFieldViewModel> LayerFields { get; }

    public bool HasLayerError => LayerFields.Any(f => f.HasError);

    // Shows saved or default settings without marking a change.
    public void Show(ApplicationSettings settings)
    {
        foreach (var field in LayerFields)
            field.Reset(settings.GetLayer(field.Layer));

        ValidateLayerNames();
    }

    public void WriteTo(ApplicationSettings draft)
    {
        foreach (var field in LayerFields)
            draft.SetLayer(field.Layer, field.Name);
    }

    /// <summary>
    /// Renames the drawing layers of the names changed since the saved settings, all or none; returns the renames made,
    /// or a ready failure message.
    /// </summary>
    public OperationResult<IReadOnlyList<LayerRename>> RenameLayers(ApplicationSettings saved)
    {
        var renames = LayerFields
            .Select(f => new LayerRename { Layer = f.Layer, OldName = saved.GetLayer(f.Layer), NewName = f.Name })
            .Where(r => !string.Equals(r.OldName, r.NewName, StringComparison.Ordinal))
            .ToList();

        if (renames.Count == 0)
            return OperationResult<IReadOnlyList<LayerRename>>.Ok([]);

        OperationResult<IReadOnlyList<LayerRename>> renamed = _drawingSettings.RenameLayers(renames);

        return renamed.IsSuccess
            ? renamed
            : OperationResult<IReadOnlyList<LayerRename>>.Fail(
                string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerRenameFailed, renamed.Message ?? ""));
    }

    // Undoes the renames of a failed apply; returns the failure message, extended when the layers stay renamed.
    public string RenameBack(IReadOnlyList<LayerRename> renamed, string message)
    {
        if (renamed.Count == 0)
            return message;

        OperationResult<IReadOnlyList<LayerRename>> back = _drawingSettings.RenameLayers(renamed.Select(r => r.Reverse()).ToList());

        return back.IsSuccess
            ? message
            : string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerRenameBackFailed, message, back.Message ?? "");
    }

    // The error texts are read again in the new language.
    public void OnLanguageChanged() => ValidateLayerNames();

    private void OnLayerNameChanged()
    {
        ValidateLayerNames();
        _changed();
    }

    // Each name must be a valid layer name of its own, not used by another layer.
    private void ValidateLayerNames()
    {
        var duplicates = LayerNameHelper.FindDuplicates(LayerFields.ToDictionary(f => f.Layer, f => f.Name));

        foreach (var field in LayerFields)
        {
            var error = LayerNameHelper.Check(field.Name);

            field.Error = error != LayerNameError.None
                ? DescribeLayerNameError(error, field.Name)
                : duplicates.Contains(field.Layer) ? Strings.Settings_LayerNameDuplicate : "";
        }

        OnPropertyChanged(nameof(HasLayerError));
    }

    private static string DescribeLayerNameError(LayerNameError error, string name) => error switch
    {
        LayerNameError.Empty => Strings.Settings_LayerNameEmpty,
        LayerNameError.EdgeSpaces => Strings.Settings_LayerNameSpaces,
        LayerNameError.TooLong => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameTooLong, LayerConstants.MaxNameLength),
        LayerNameError.InvalidCharacters => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameInvalid,
            LayerConstants.InvalidNameCharacters),
        LayerNameError.Reserved => string.Format(CultureInfo.InvariantCulture, Strings.Settings_LayerNameReserved, name),
        _ => "",
    };
}
