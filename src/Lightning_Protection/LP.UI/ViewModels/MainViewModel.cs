using System.Collections.ObjectModel;
using System.Globalization;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;
using LP.UI.ViewModels.Settings;

namespace LP.UI.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ILightningProtectorRepository _repository;
    private readonly IProtectionAreaRepository _areaRepository;
    private readonly IDialogService _dialogService;
    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly ILanguageSwitcher _languageSwitcher;
    private readonly ISettingsStore _settingsStore;
    private readonly IDatabaseConnection _database;
    private readonly ILightningProtectorRecordRepositoryFactory _records;

    private PageViewModel _selectedPage;

    public MainViewModel(ILightningProtectorRepository repository, IProtectionAreaRepository areaRepository, IDialogService dialogService,
        IDrawingSettingsRepository drawingSettings, ISettingsStore settingsStore, IDatabaseConnection database,
        ILightningProtectorRecordRepositoryFactory records,
        ILanguageSwitcher languageSwitcher)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _areaRepository = areaRepository ?? throw new ArgumentNullException(nameof(areaRepository));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _languageSwitcher = languageSwitcher ?? throw new ArgumentNullException(nameof(languageSwitcher));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _records = records ?? throw new ArgumentNullException(nameof(records));

        SettingsPage = new SettingsPageViewModel(settingsStore, _drawingSettings, _dialogService, database, records);
        SettingsPage.LanguageApplied += (_, _) => OnLanguageApplied();
        _languageSwitcher.SetLanguage(SettingsPage.Language);

        // Read after the language is set, so its texts are in that language.
        StatusBar = new StatusBarViewModel(_drawingSettings, settingsStore, database);
        SettingsPage.Applied += (_, _) => StatusBar.Refresh();

        Pages = [];
        AddPages();
        _selectedPage = Pages[0];
    }

    // The assembly version comes from Version in Directory.Build.props
    public string WindowTitle =>
        string.Format(CultureInfo.InvariantCulture, Strings.Main_WindowTitle, typeof(MainViewModel).Assembly.GetName().Version?.ToString(3));

    public StatusBarViewModel StatusBar { get; }

    // The sidebar pages; the settings page is apart from them, at the bottom of the sidebar.
    public ObservableCollection<PageViewModel> Pages { get; }

    public SettingsPageViewModel SettingsPage { get; }

    public PageViewModel SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!SetProperty(ref _selectedPage, value))
                return;

            OnPropertyChanged(nameof(SelectedNavPage));
            OnPropertyChanged(nameof(IsSettingsSelected));
            value.Refresh();
        }
    }

    // The selection of the sidebar list: none while the settings page is selected, and the list never clears the selection.
    public PageViewModel? SelectedNavPage
    {
        get => IsSettingsSelected ? null : SelectedPage;
        set
        {
            if (value is not null)
                SelectedPage = value;
        }
    }

    public bool IsSettingsSelected
    {
        get => SelectedPage == SettingsPage;
        set
        {
            if (value)
                SelectedPage = SettingsPage;
        }
    }

    public void Refresh()
    {
        foreach (PageViewModel page in Pages)
            page.Refresh();

        SettingsPage.Refresh();
        StatusBar.Refresh();
    }

    private void AddPages()
    {
        PageViewModel[] pages =
        [
            new LightningProtectorsPageViewModel(_repository, _drawingSettings, _dialogService, _settingsStore, _database, _records),
            new ProtectionAreasPageViewModel(_areaRepository, _dialogService),
            .. CalculationMethodOption.All
                .Where(m => m.HasWindowPage)
                .Select(m => new CalculationMethodPageViewModel(m, _repository, _areaRepository, _dialogService)),
        ];

        foreach (PageViewModel page in pages)
        {
            page.DrawingChanged += (sender, _) => RefreshOtherPages(sender);
            Pages.Add(page);
        }
    }

    // The pages read their texts once, so they are made again in the new language (their inputs are not kept);
    // the settings page stays selected.
    private void OnLanguageApplied()
    {
        _languageSwitcher.SetLanguage(SettingsPage.Language);

        Pages.Clear();
        AddPages();

        foreach (PageViewModel page in Pages)
            page.Refresh();

        SettingsPage.OnLanguageChanged();
        StatusBar.Refresh();
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(SelectedNavPage));
    }

    private void RefreshOtherPages(object? changedPage)
    {
        foreach (PageViewModel page in Pages.Where(p => p != changedPage))
            page.Refresh();
    }
}
