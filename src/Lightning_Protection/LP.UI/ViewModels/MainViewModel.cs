using System.Collections.ObjectModel;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Infrastructure;
using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;
using LP.UI.ViewModels.ProtectionAreas;

namespace LP.UI.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ILightningProtectorRepository _repository;

    private PageViewModel _selectedPage;
    private string _sourceName;

    public MainViewModel(ILightningProtectorRepository repository, IProtectionAreaRepository areaRepository, IDialogService dialogService)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _sourceName = repository.SourceName;
        Pages =
        [
            new LightningProtectorsPageViewModel(repository, dialogService),
            new ProtectionAreasPageViewModel(areaRepository, dialogService),
            .. CalculationMethodOption.All.Select(m => new CalculationMethodPageViewModel(m, repository, areaRepository, dialogService)),
        ];
        _selectedPage = Pages[0];

        foreach (PageViewModel page in Pages)
            page.DrawingChanged += (sender, _) => RefreshOtherPages(sender);
    }

    // The assembly version comes from Version in Directory.Build.props
    public string WindowTitle { get; } = $"Lightning Protection v{typeof(MainViewModel).Assembly.GetName().Version?.ToString(3)}";

    public string SourceName { get => _sourceName; private set => SetProperty(ref _sourceName, value); }

    public ObservableCollection<PageViewModel> Pages { get; }

    public PageViewModel SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (SetProperty(ref _selectedPage, value))
                value.Refresh();
        }
    }

    public void Refresh()
    {
        SourceName = _repository.SourceName;

        foreach (PageViewModel page in Pages)
            page.Refresh();
    }

    private void RefreshOtherPages(object? changedPage)
    {
        foreach (PageViewModel page in Pages.Where(p => p != changedPage))
            page.Refresh();
    }
}
