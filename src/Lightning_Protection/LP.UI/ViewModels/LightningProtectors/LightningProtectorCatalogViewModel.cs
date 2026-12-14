using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.ViewModels.Settings;

namespace LP.UI.ViewModels.LightningProtectors;

/// <summary>
/// The lightning protector records of the database as a catalog: lists them, filters them by name and type and,
/// for the selected record, places protectors on the drawing one after another until the user cancels.
/// </summary>
public class LightningProtectorCatalogViewModel : ObservableObject
{
    private readonly ILightningProtectorRepository _repository;
    private readonly List<LightningProtectorRecordItemViewModel> _all = [];

    private LightningProtectorRecordItemViewModel? _selectedRecord;
    private string _searchText = "";
    private string _selectedTypeFilter;
    private string _loadError = "";

    public LightningProtectorCatalogViewModel(ILightningProtectorRecordRepository records, ILightningProtectorRepository repository, string path)
    {
        if (records is null)
            throw new ArgumentNullException(nameof(records));

        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        Path = path ?? "";

        var loaded = records.GetAll();

        if (loaded.IsSuccess)
            _all.AddRange(loaded.Result.Select(r => new LightningProtectorRecordItemViewModel(r)));
        else
            _loadError = loaded.Message ?? Strings.DatabaseRecords_NotLoaded;

        var knownTypes = LightningProtectorTypeOption.All.Select(t => DisplayTexts.ProtectorType(t.Name));
        TypeFilters = [Strings.Catalog_AllTypes, .. knownTypes.Concat(_all.Select(r => r.TypeText)).Distinct(StringComparer.OrdinalIgnoreCase)];
        _selectedTypeFilter = TypeFilters[0];

        InsertCommand = new RelayCommand(RequestInsert, () => SelectedRecord is not null);

        ApplyFilter();
    }

    public event EventHandler<bool>? CloseRequested;

    public string Path { get; }

    public ObservableCollection<LightningProtectorRecordItemViewModel> Records { get; } = [];

    public IReadOnlyList<string> TypeFilters { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? ""))
                ApplyFilter();
        }
    }

    public string SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedTypeFilter, value))
                ApplyFilter();
        }
    }

    public LightningProtectorRecordItemViewModel? SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            if (!SetProperty(ref _selectedRecord, value))
                return;

            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(HeightText));
            OnPropertyChanged(nameof(TypeText));
            OnPropertyChanged(nameof(Description));
        }
    }

    // The values come from the selected record and cannot be changed here.
    public string Name => SelectedRecord?.Name ?? "";

    public string HeightText => SelectedRecord?.HeightText ?? "";

    public string TypeText => SelectedRecord?.TypeText ?? "";

    public string Description => SelectedRecord?.Description ?? "";

    // No records at all, as opposed to no records that match the filter.
    public bool IsEmpty => _all.Count == 0 && !HasLoadError;

    public bool HasRecords => _all.Count > 0;

    public bool HasNoMatches => HasRecords && Records.Count == 0;

    public string LoadError => _loadError;

    public bool HasLoadError => _loadError.Length > 0;

    public string SourceText =>
        string.Format(CultureInfo.InvariantCulture, Strings.Catalog_Source, System.IO.Path.GetFileName(Path), _all.Count);

    public ICommand InsertCommand { get; }

    public IReadOnlyList<int> Inserted { get; private set; } = [];

    public string ErrorMessage { get; private set; } = "";

    /// <summary>Places protectors of the selected record on the drawing until the user cancels, keeping their numbers or the error.</summary>
    public void Insert()
    {
        if (SelectedRecord is null)
            return;

        var record = SelectedRecord.Record;

        OperationResult<IReadOnlyList<int>> inserted = _repository.InsertRepeatedly(new LightningProtectorCatalogInsertDto
        {
            Name = record.Name,
            Type = record.Type,
            HeightM = record.HeightM,
            Description = record.Description,
        });

        Inserted = inserted.IsSuccess ? inserted.Result ?? [] : [];
        ErrorMessage = inserted.IsSuccess ? "" : inserted.Message ?? "";
    }

    private void RequestInsert()
    {
        if (SelectedRecord is not null)
            CloseRequested?.Invoke(this, true);
    }

    // Shows the records whose name contains the search text and whose type is the chosen one, keeping the selection when it stays visible.
    private void ApplyFilter()
    {
        var selected = SelectedRecord;
        var search = SearchText.Trim();
        var allTypes = SelectedTypeFilter == TypeFilters[0];

        Records.Clear();

        foreach (var record in _all)
        {
            if (search.Length > 0 && record.Name.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0)
                continue;

            if (!allTypes && !string.Equals(record.TypeText, SelectedTypeFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            Records.Add(record);
        }

        SelectedRecord = selected is not null && Records.Contains(selected) ? selected : Records.FirstOrDefault();

        OnPropertyChanged(nameof(HasNoMatches));
    }
}
