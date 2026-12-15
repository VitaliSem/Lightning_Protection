using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;

namespace LP.UI.ViewModels;

/// <summary>
/// The status bar of the main window: the active drawing, the database file of the saved settings with whether it connects,
/// and the drawing's scale, units and precision. The values are read again on every refresh.
/// </summary>
public class StatusBarViewModel : ObservableObject
{
    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly ISettingsStore _settingsStore;
    private readonly IDatabaseConnection _database;

    private string _drawingText = "";
    private string _databaseText = "";
    private bool _isDatabaseConnected;
    private string _drawingSettingsText = "";

    public StatusBarViewModel(IDrawingSettingsRepository drawingSettings, ISettingsStore settingsStore, IDatabaseConnection database)
    {
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _database = database ?? throw new ArgumentNullException(nameof(database));

        Refresh();
    }

    public string DrawingText { get => _drawingText; private set => SetProperty(ref _drawingText, value); }

    public string DatabaseText { get => _databaseText; private set => SetProperty(ref _databaseText, value); }

    public bool IsDatabaseConnected { get => _isDatabaseConnected; private set => SetProperty(ref _isDatabaseConnected, value); }

    // Empty while the drawing settings cannot be read, e.g. no drawing is open.
    public string DrawingSettingsText
    {
        get => _drawingSettingsText;
        private set
        {
            if (SetProperty(ref _drawingSettingsText, value))
                OnPropertyChanged(nameof(HasDrawingSettings));
        }
    }

    public bool HasDrawingSettings => DrawingSettingsText.Length > 0;

    // The drawing may have been switched, the settings applied or the database file changed outside the application.
    public void Refresh()
    {
        var drawingName = _drawingSettings.GetDrawingName();

        DrawingText = drawingName.IsSuccess
            ? string.Format(CultureInfo.InvariantCulture, Strings.Main_StatusDrawing, drawingName.Result)
            : Strings.Main_StatusNoDrawing;

        RefreshDatabase();
        DrawingSettingsText = ReadDrawingSettings();
    }

    private void RefreshDatabase()
    {
        var path = DatabasePathHelper.Resolve(_settingsStore.Load().Result);
        var checkedState = _database.Check(path);

        IsDatabaseConnected = checkedState.IsSuccess && checkedState.Result == DatabaseConnectionState.Connected;
        DatabaseText = string.Format(CultureInfo.InvariantCulture, Strings.Main_StatusDatabase, System.IO.Path.GetFileName(path));
    }

    private string ReadDrawingSettings()
    {
        var scales = _drawingSettings.GetScales();
        var units = _drawingSettings.GetUnits();
        var precision = _drawingSettings.GetPrecision();

        if (!scales.IsSuccess || !units.IsSuccess || !precision.IsSuccess)
            return "";

        var unit = DrawingUnitOption.Find(units.Result.Current);
        var unitText = unit is null ? units.Result.Name : DisplayTexts.DrawingUnitShortName(unit);

        return string.Format(CultureInfo.InvariantCulture, Strings.Main_StatusDrawingSettings, scales.Result.Current, unitText, precision.Result);
    }
}
