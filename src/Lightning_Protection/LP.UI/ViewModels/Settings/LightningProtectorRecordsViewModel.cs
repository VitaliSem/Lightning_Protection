using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.Settings;

/// <summary>
/// The lightning protector records of the database file: lists them and creates, updates or deletes them through the
/// form under the list. Every change is written to the file at once and the list is read again from it.
/// </summary>
public class LightningProtectorRecordsViewModel : ValidatableViewModel
{
    private readonly ILightningProtectorRecordRepository _repository;
    private readonly IReadOnlyList<LightningProtectorTypeOption> _knownTypes;

    private LightningProtectorRecordItemViewModel? _selectedRecord;
    private IReadOnlyList<LightningProtectorTypeOption> _types;
    private string _name = "";
    private LightningProtectorTypeOption _selectedType;
    private string _heightText = "";
    private string _description = "";
    private string _statusMessage = "";
    private bool _isStatusError;

    // Errors are shown from the first Add or Update on and then follow every change, until another record is selected.
    private bool _showErrors;

    public LightningProtectorRecordsViewModel(ILightningProtectorRecordRepository repository, string path)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        Path = path ?? "";

        _knownTypes = LightningProtectorTypeOption.All.Select(LocalizeType).ToList();
        _types = _knownTypes;
        _selectedType = _knownTypes[0];

        AddCommand = new RelayCommand(Add);
        UpdateCommand = new RelayCommand(Update, () => HasSelection);
        DeleteCommand = new RelayCommand(Delete, () => HasSelection);
        ClearSelectionCommand = new RelayCommand(() => SelectedRecord = null);

        Load(null);
    }

    public string Path { get; }

    public ObservableCollection<LightningProtectorRecordItemViewModel> Records { get; } = [];

    public string HeaderText => string.Format(CultureInfo.InvariantCulture, Strings.DatabaseRecords_Header, Path, Records.Count);

    // Selecting a record fills the form with its values; no selection is a new record.
    public LightningProtectorRecordItemViewModel? SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            if (!SetProperty(ref _selectedRecord, value))
                return;

            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(FormTitle));
            OnPropertyChanged(nameof(HintText));
            Fill(value);
            SetStatus("", false);
        }
    }

    public bool HasSelection => SelectedRecord is not null;

    public string FormTitle => SelectedRecord is null
        ? Strings.DatabaseRecords_NewRecord
        : string.Format(CultureInfo.InvariantCulture, Strings.DatabaseRecords_SelectedRecord, SelectedRecord.Name);

    public IReadOnlyList<LightningProtectorTypeOption> Types
    {
        get => _types;
        private set => SetProperty(ref _types, value);
    }

    public int MaxNameLength => LightningProtectorRecordService.MaxTitleLength;

    public int MaxDescriptionLength => LightningProtectorRecordService.MaxDescriptionLength;

    public string Name { get => _name; set => SetInput(ref _name, value); }

    // A record always has a type, so the selector never goes back to no selection.
    public LightningProtectorTypeOption SelectedType
    {
        get => _selectedType;
        set
        {
            if (value is not null)
                SetProperty(ref _selectedType, value);
        }
    }

    public string HeightText { get => _heightText; set => SetInput(ref _heightText, value); }

    public string Description { get => _description; set => SetInput(ref _description, value); }

    public string StatusMessage => _statusMessage;

    public bool HasStatus => _statusMessage.Length > 0;

    public bool IsStatusError => _isStatusError;

    public bool HasSuccessStatus => HasStatus && !IsStatusError;

    // The status line shows the hint until an operation reports its outcome there.
    public bool ShowsHint => !HasStatus;

    public string HintText => SelectedRecord is null ? Strings.DatabaseRecords_SelectRowHint : Strings.DatabaseRecords_EditHint;

    public ICommand AddCommand { get; }

    public ICommand UpdateCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand ClearSelectionCommand { get; }

    private void Add()
    {
        if (!ValidateForm())
            return;

        OperationResult<LightningProtectorRecord> created = _repository.Create(CreateDto());

        if (!created.IsSuccess)
        {
            SetStatus(created.Message ?? Strings.DatabaseRecords_NotAdded, true);
            return;
        }

        Load(created.Result.Id);
        SetStatus(string.Format(CultureInfo.InvariantCulture, Strings.DatabaseRecords_Added, created.Result.Title), false);
    }

    private void Update()
    {
        if (SelectedRecord is null || !ValidateForm())
            return;

        OperationResult<LightningProtectorRecord> updated = _repository.Update(SelectedRecord.Id, CreateDto());

        if (!updated.IsSuccess)
        {
            SetStatus(updated.Message ?? Strings.DatabaseRecords_NotUpdated, true);
            return;
        }

        Load(updated.Result.Id);
        SetStatus(string.Format(CultureInfo.InvariantCulture, Strings.DatabaseRecords_Updated, updated.Result.Title), false);
    }

    private void Delete()
    {
        var record = SelectedRecord;

        if (record is null)
            return;

        OperationResult<bool> deleted = _repository.Delete(record.Id);

        if (!deleted.IsSuccess)
        {
            SetStatus(deleted.Message ?? Strings.DatabaseRecords_NotDeleted, true);
            return;
        }

        Load(null);
        SetStatus(string.Format(CultureInfo.InvariantCulture, Strings.DatabaseRecords_Deleted, record.Name), false);
    }

    // Reads the records again and selects the given one; a failed read keeps the list empty and says why.
    private void Load(Guid? selectedId)
    {
        var loaded = _repository.GetAll();

        Records.Clear();

        if (loaded.IsSuccess)
        {
            foreach (var record in loaded.Result)
                Records.Add(new LightningProtectorRecordItemViewModel(record));
        }

        OnPropertyChanged(nameof(HeaderText));
        SelectedRecord = selectedId is null ? null : Records.FirstOrDefault(r => r.Id == selectedId);

        if (!loaded.IsSuccess)
            SetStatus(loaded.Message ?? Strings.DatabaseRecords_NotLoaded, true);
    }

    private void Fill(LightningProtectorRecordItemViewModel? item)
    {
        _showErrors = false;
        ClearErrors();

        var record = item?.Record;
        var type = (record?.Type ?? "").Trim();
        LightningProtectorTypeOption? known = type.Length == 0 ? null
            : _knownTypes.FirstOrDefault(t => string.Equals(t.Name, type, StringComparison.OrdinalIgnoreCase));

        if (type.Length > 0 && known is null)
        {
            known = new LightningProtectorTypeOption(type, Strings.ProtectorDialog_UnknownTypeDescription);
            Types = [known, .. _knownTypes];
        }
        else
        {
            Types = _knownTypes;
        }

        SetProperty(ref _name, record?.Title ?? "", nameof(Name));
        SetProperty(ref _selectedType, known ?? _knownTypes[0], nameof(SelectedType));
        SetProperty(ref _heightText, record is null ? "" : LightningProtectorItemViewModel.FormatMeters(record.HeightM), nameof(HeightText));
        SetProperty(ref _description, record?.Description ?? "", nameof(Description));
    }

    private LightningProtectorRecordDto CreateDto() => new()
    {
        Title = Name,
        Type = SelectedType.Name,
        HeightM = LightningProtectorDialogViewModel.TryParseNumber(HeightText, out var height) ? height : 0,
        Description = Description,
    };

    private bool ValidateForm()
    {
        _showErrors = true;
        SetStatus("", false);

        return Validate();
    }

    // Updates the error of every field; true when the form is valid.
    private bool Validate()
    {
        SetError(nameof(Name), ValidateName());
        SetError(nameof(HeightText), ValidateHeight(HeightText));
        SetError(nameof(Description), ValidateTextLength(Description, MaxDescriptionLength, Strings.ProtectorDialog_DescriptionField));

        return !HasErrors;
    }

    // Names may repeat: records are told apart by their id.
    private string? ValidateName() =>
        string.IsNullOrWhiteSpace(Name)
            ? Strings.DatabaseRecords_NameRequired
            : ValidateTextLength(Name, MaxNameLength, Strings.DatabaseRecords_ColumnName);

    private static string? ValidateHeight(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Strings.ProtectorDialog_HeightRequired;

        if (!LightningProtectorDialogViewModel.TryParseNumber(text, out var height))
            return Strings.ProtectorDialog_HeightNotNumber;

        if (height <= 0)
            return Strings.ProtectorDialog_HeightNotPositive;

        return height > LightningProtectorRecordService.MaxHeightM
            ? string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_HeightTooLarge, LightningProtectorRecordService.MaxHeightM)
            : null;
    }

    private static string? ValidateTextLength(string text, int maxLength, string fieldName)
    {
        var length = (text ?? "").Trim().Length;

        return length > maxLength
            ? string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_TextTooLong, fieldName, maxLength, length)
            : null;
    }

    private void SetInput(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref field, value ?? "", propertyName) && _showErrors)
            Validate();
    }

    private void ClearErrors()
    {
        SetError(nameof(Name), null);
        SetError(nameof(HeightText), null);
        SetError(nameof(Description), null);
    }

    private void SetStatus(string message, bool isError)
    {
        _statusMessage = message;
        _isStatusError = isError;
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(HasStatus));
        OnPropertyChanged(nameof(IsStatusError));
        OnPropertyChanged(nameof(HasSuccessStatus));
        OnPropertyChanged(nameof(ShowsHint));
    }

    private static LightningProtectorTypeOption LocalizeType(LightningProtectorTypeOption type) =>
        new(type.Name, DisplayTexts.ProtectorTypeDescription(type), DisplayTexts.ProtectorType(type.Name));
}
