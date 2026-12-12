using System.Globalization;
using System.Windows.Input;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;

namespace LP.UI.ViewModels.Settings.Tabs;

/// <summary>
/// The Database tab: the SQLite file of the application settings, chosen through a file dialog, and whether it connects.
/// A file that does not connect is shown as an error and never replaced by another one.
/// </summary>
public class DatabaseSettingsViewModel : ObservableObject
{
    private readonly IDialogService _dialogService;
    private readonly IDatabaseConnection _connection;
    private readonly Action _changed;

    private string _path = DatabasePathHelper.GetUserDatabasePath();
    private string _savedPath = DatabasePathHelper.GetUserDatabasePath();
    private DatabaseConnectionState _state = DatabaseConnectionState.None;
    private string _failureMessage = "";

    public DatabaseSettingsViewModel(IDialogService dialogService, IDatabaseConnection connection, Action changed)
    {
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _changed = changed ?? throw new ArgumentNullException(nameof(changed));

        BrowseCommand = new RelayCommand(Browse);
    }

    // The database file of the draft: the chosen one, or the default per-user database.
    public string Path => _path;

    public DatabaseConnectionState State
    {
        get => _state;
        private set
        {
            if (!SetProperty(ref _state, value))
                return;

            OnPropertyChanged(nameof(IsConnected));
            OnPropertyChanged(nameof(HasError));
            OnPropertyChanged(nameof(HasDatabaseError));
            OnPropertyChanged(nameof(ErrorText));
        }
    }

    public bool IsConnected => State == DatabaseConnectionState.Connected;

    public bool HasError => State is DatabaseConnectionState.FileNotFound or DatabaseConnectionState.Failed;

    // A newly chosen file that does not connect cannot be saved; a saved one that fails leaves the other tabs free to apply.
    public bool HasDatabaseError => HasError && !string.Equals(_path, _savedPath, StringComparison.OrdinalIgnoreCase);

    public string ErrorText => State switch
    {
        DatabaseConnectionState.FileNotFound => Strings.Settings_DatabaseNotFound,
        DatabaseConnectionState.Failed => string.Format(CultureInfo.InvariantCulture, Strings.Settings_DatabaseFailed, _failureMessage),
        _ => "",
    };

    public ICommand BrowseCommand { get; }

    // Shows saved or default settings without marking a change; the saved settings tell which file is already kept.
    public void Show(ApplicationSettings settings, ApplicationSettings saved)
    {
        _savedPath = DatabasePathHelper.Resolve(saved);
        _path = DatabasePathHelper.Resolve(settings);
        OnPropertyChanged(nameof(Path));
        Check();
    }

    public void WriteTo(ApplicationSettings draft) =>
        draft.DatabasePath = DatabasePathHelper.IsUserDatabasePath(_path) ? null : _path;

    // The file may have been created, removed or replaced outside the application.
    public void Refresh() => Check();

    public void OnLanguageChanged() => OnPropertyChanged(string.Empty);

    private void Browse()
    {
        var chosen = _dialogService.AskDatabaseOpenPath(_path);

        if (chosen is null || string.Equals(chosen, _path, StringComparison.OrdinalIgnoreCase))
            return;

        _path = chosen;
        OnPropertyChanged(nameof(Path));
        Check();
        _changed();
    }

    private void Check()
    {
        var checkedState = _connection.Check(_path);

        _failureMessage = checkedState.Message ?? "";
        State = checkedState.IsSuccess ? checkedState.Result : DatabaseConnectionState.Failed;
        OnPropertyChanged(nameof(HasDatabaseError));
        OnPropertyChanged(nameof(ErrorText));
    }
}
