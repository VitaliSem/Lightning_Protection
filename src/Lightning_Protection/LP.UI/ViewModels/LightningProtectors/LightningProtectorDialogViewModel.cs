using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Database;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.Core.Services;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;

namespace LP.UI.ViewModels.LightningProtectors;

/// <summary>
/// The add and edit dialog: collects the protector values, validates them and inserts a new protector
/// or updates the edited one through the repository; a new protector can also be saved as a database record,
/// and an edited one linked to a record can update that record together with the other protectors linked to it.
/// </summary>
public class LightningProtectorDialogViewModel : ValidatableViewModel
{
    private static LightningProtectorTypeOption? _noType;
    private static CultureInfo? _noTypeCulture;

    private readonly ILightningProtectorRepository _repository;
    private readonly ILightningProtectorRecordRepository? _records;
    private readonly int? _editedNumber;
    private readonly Guid? _recordId;
    private readonly int _coordinateDecimals;
    private Point3D? _pickedPosition;

    private string _name = "";
    private string _title = "";
    private LightningProtectorTypeOption _selectedType = NoType;
    private string _heightText = "";
    private string _baseHeightText = "";
    private string _xText = "";
    private string _yText = "";
    private string _description = "";
    private bool _isActive = true;
    private bool _removeProtectionAreas;
    private bool _saveAsTemplate;
    private bool _updateRecord;

    // Shown together in the box at the bottom of the form: the error shared by several fields
    // (the coordinates) and the outcome of a failed save or pick.
    private string _formError = "";
    private string _outcomeMessage = "";

    // Errors are shown from the first confirmation on and then follow every change.
    private bool _showErrors;

    // Without the records of a connected database the new protector cannot be saved as a template.
    public LightningProtectorDialogViewModel(
        ILightningProtectorRepository repository, int nextNumber, int coordinateDecimals = DrawingPrecision.Max,
        ILightningProtectorRecordRepository? records = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _records = records;
        _coordinateDecimals = coordinateDecimals;
        WindowTitle = Strings.ProtectorDialog_AddTitle;
        NumberHintText = string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_NumberHint, nextNumber);
        PositionHintText = Strings.ProtectorDialog_AddPositionHint;
        Types = [NoType, .. LightningProtectorTypeOption.All.Select(LocalizeType)];

        ConfirmCommand = new RelayCommand(Confirm);
        PickCommand = new RelayCommand(RequestPick, () => IsAddMode);
    }

    /// <summary>
    /// Opens the dialog in edit mode, filled with the current values of the protector; with the records of a connected
    /// database, a protector linked to a record can also update that record and the other protectors linked to it.
    /// </summary>
    public LightningProtectorDialogViewModel(
        ILightningProtectorRepository repository, LightningProtectorListEntry entry, int coordinateDecimals = DrawingPrecision.Max,
        ILightningProtectorRecordRepository? records = null)
        : this(repository, (entry ?? throw new ArgumentNullException(nameof(entry))).Data.Number, coordinateDecimals, records)
    {
        LightningProtectorBlockData data = entry.Data;
        var numberText = "#" + data.Number.ToString(CultureInfo.InvariantCulture);

        _editedNumber = data.Number;
        _recordId = Guid.TryParse(data.DbIdentifier, out var recordId) ? recordId : null;
        WindowTitle = string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_EditTitle,
            string.IsNullOrWhiteSpace(data.Name) ? numberText : $"{numberText} {data.Name}");
        NumberHintText = string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_EditNumberHint, data.Number);
        PositionHintText = string.IsNullOrEmpty(entry.LayoutName)
            ? Strings.ProtectorDialog_EditPositionHint
            : string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_PaperSpacePositionHint, entry.LayoutName)
              + Strings.ProtectorDialog_EditPositionHint;

        _name = data.Name ?? "";
        _title = data.Title ?? "";
        _heightText = LightningProtectorItemViewModel.FormatMeters(data.HeightM);
        _baseHeightText = data.BaseHeightM.HasValue ? LightningProtectorItemViewModel.FormatMeters(data.BaseHeightM.Value) : "";
        _xText = LightningProtectorItemViewModel.FormatCoordinate(entry.Position?.X ?? 0, coordinateDecimals);
        _yText = LightningProtectorItemViewModel.FormatCoordinate(entry.Position?.Y ?? 0, coordinateDecimals);
        _description = data.Description ?? "";
        _isActive = data.IsActive;

        var type = (data.Type ?? "").Trim();

        if (type.Length == 0)
            return;

        LightningProtectorTypeOption? known = Types.Skip(1)
            .FirstOrDefault(t => string.Equals(t.Name, type, StringComparison.OrdinalIgnoreCase));

        if (known is null)
        {
            known = new LightningProtectorTypeOption(type, Strings.ProtectorDialog_UnknownTypeDescription);
            Types = [NoType, known, .. Types.Skip(1)];
        }

        _selectedType = known;
    }

    public event EventHandler<bool>? CloseRequested;

    public bool IsEditMode => _editedNumber.HasValue;

    public bool IsAddMode => !IsEditMode;

    public string WindowTitle { get; }

    public string ConfirmText => IsEditMode ? Strings.ProtectorDialog_Save : Strings.ProtectorDialog_Add;

    public string NumberHintText { get; }

    public string PositionHintText { get; }

    public int MaxNameLength => LightningProtectorBlockService.MaxNameLength;

    public int MaxTitleLength => LightningProtectorBlockService.MaxTitleLength;

    public int MaxDescriptionLength => LightningProtectorBlockService.MaxDescriptionLength;

    // One entry per language, so the entry stays the same object while a dialog is open.
    public static LightningProtectorTypeOption NoType
    {
        get
        {
            if (_noType is null || _noTypeCulture != Strings.Culture)
            {
                _noType = new LightningProtectorTypeOption(Strings.ProtectorDialog_NoType, Strings.ProtectorDialog_NoTypeDescription);
                _noTypeCulture = Strings.Culture;
            }

            return _noType;
        }
    }

    public IReadOnlyList<LightningProtectorTypeOption> Types { get; }

    public string Name { get => _name; set => SetInput(ref _name, value); }

    public string Title { get => _title; set => SetInput(ref _title, value); }

    // Optional: None is selected by default, and the selector never goes back to no selection.
    public LightningProtectorTypeOption SelectedType
    {
        get => _selectedType;
        set
        {
            if (value is null || !SetProperty(ref _selectedType, value))
                return;

            // A record needs a type, so None takes the template and record options away.
            if (value == NoType)
            {
                SetSaveAsTemplate(false);
                SetUpdateRecord(false);
            }

            OnPropertyChanged(nameof(CanSaveAsTemplate));
            OnPropertyChanged(nameof(SaveAsTemplateToolTip));
            OnPropertyChanged(nameof(CanUpdateRecord));
            OnPropertyChanged(nameof(UpdateRecordToolTip));
        }
    }

    public string HeightText { get => _heightText; set => SetInput(ref _heightText, value); }

    public string BaseHeightText { get => _baseHeightText; set => SetInput(ref _baseHeightText, value); }

    public string XText { get => _xText; set => SetInput(ref _xText, value); }

    public string YText { get => _yText; set => SetInput(ref _yText, value); }

    public string Description { get => _description; set => SetInput(ref _description, value); }

    // A new protector is always added as active; only an edited one can be switched.
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (IsEditMode)
                SetProperty(ref _isActive, value);
        }
    }

    // Only an edited protector can have protection areas; they are kept unless the user opts in.
    public bool RemoveProtectionAreas
    {
        get => _removeProtectionAreas;
        set
        {
            if (IsEditMode)
                SetProperty(ref _removeProtectionAreas, value);
        }
    }

    // Only a new protector with a type can be saved, and only while the database connects.
    public bool SaveAsTemplate
    {
        get => _saveAsTemplate;
        set
        {
            if (!value || CanSaveAsTemplate)
                SetSaveAsTemplate(value);
        }
    }

    // Only an edited protector linked to a record can update it, with a type and only while the database connects.
    public bool UpdateRecord
    {
        get => _updateRecord;
        set
        {
            if (!value || CanUpdateRecord)
                SetUpdateRecord(value);
        }
    }

    // The title becomes the name of the record.
    public bool IsTitleRequired => SaveAsTemplate || UpdateRecord;

    public bool CanSaveAsTemplate => IsAddMode && _records is not null && SelectedType != NoType;

    public string SaveAsTemplateToolTip =>
        _records is null ? Strings.Protectors_CatalogUnavailable
        : SelectedType == NoType ? Strings.ProtectorDialog_SaveAsTemplateNeedsType
        : Strings.ProtectorDialog_SaveAsTemplateToolTip;

    public bool CanUpdateRecord => IsEditMode && _recordId.HasValue && _records is not null && SelectedType != NoType;

    // Only says why the checkbox is disabled; the hint under it describes what it does.
    public string? UpdateRecordToolTip =>
        !_recordId.HasValue ? Strings.ProtectorDialog_UpdateRecordNotLinked
        : _records is null ? Strings.Protectors_CatalogUnavailable
        : SelectedType == NoType ? Strings.ProtectorDialog_UpdateRecordNeedsType
        : null;

    public string ErrorMessage =>
        string.Join("\n", new[] { _formError, _outcomeMessage }.Where(m => m.Length > 0));

    public bool HasErrorMessage => ErrorMessage.Length > 0;

    public bool IsPickRequested { get; private set; }

    public LightningProtectorBlockData? Saved { get; private set; }

    public int DeletedAreaCount { get; private set; }

    public LightningProtectorRecord? SavedTemplate { get; private set; }

    // Why the record was not saved while the protector itself was inserted; empty otherwise.
    public string TemplateSaveError { get; private set; } = "";

    // Why the inserted protector was not linked to its saved record; empty otherwise.
    public string TemplateLinkError { get; private set; } = "";

    public LightningProtectorRecord? UpdatedRecord { get; private set; }

    // Why the record was not updated while the protector itself was; empty otherwise.
    public string RecordUpdateError { get; private set; } = "";

    public int LinkedUpdatedCount { get; private set; }

    // Why the other protectors of the updated record were not updated; empty otherwise.
    public string LinkedUpdateError { get; private set; } = "";

    public ICommand ConfirmCommand { get; }

    public ICommand PickCommand { get; }

    /// <summary>Picks the position through the repository; a failed pick keeps the entered coordinates and reports why.</summary>
    public void PickPosition()
    {
        IsPickRequested = false;

        OperationResult<Point3D> picked = _repository.PickPosition();

        if (!picked.IsSuccess || picked.Result is null)
        {
            SetOutcome(picked.Message ?? "");
            return;
        }

        SetOutcome("");
        XText = LightningProtectorItemViewModel.FormatCoordinate(picked.Result.X, _coordinateDecimals);
        YText = LightningProtectorItemViewModel.FormatCoordinate(picked.Result.Y, _coordinateDecimals);
        _pickedPosition = picked.Result;
    }

    /// <summary>
    /// Parses a number written with a dot or a comma as the decimal separator; false when the text is not a finite number.
    /// </summary>
    public static bool TryParseNumber(string text, out double value)
    {
        var normalized = (text ?? "").Trim().Replace(',', '.');

        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private void Confirm()
    {
        _showErrors = true;
        SetOutcome("");

        if (!Validate())
            return;

        var (saved, message) = _editedNumber.HasValue ? Update(_editedNumber.Value) : Insert();

        if (saved is null)
        {
            SetOutcome(message.Length > 0 ? message
                : IsEditMode ? Strings.ProtectorDialog_NotUpdated
                : Strings.ProtectorDialog_NotAdded);
            return;
        }

        Saved = saved;

        // The protector is already on the drawing, so a record that fails is reported without keeping the dialog open.
        if (IsAddMode && SaveAsTemplate)
            SaveTemplate(saved.Number);
        else if (IsEditMode && UpdateRecord)
            UpdateLinkedRecord(saved.Number);

        CloseRequested?.Invoke(this, true);
    }

    private void SaveTemplate(int number)
    {
        OperationResult<LightningProtectorRecord> created = _records!.Create(CreateRecordDto());

        if (!created.IsSuccess || created.Result is null)
        {
            TemplateSaveError = created.Message ?? Strings.ProtectorDialog_TemplateNotSaved;
            return;
        }

        SavedTemplate = created.Result;

        var linked = _repository.Link(number, created.Result.Id);

        if (!linked.IsSuccess)
            TemplateLinkError = linked.Message ?? Strings.ProtectorDialog_TemplateNotLinked;
    }

    /// <summary>
    /// Writes the values of the edited protector to its database record and then gives the other protectors linked to
    /// that record the same values, deleting their protection areas when the user chose so for the edited one.
    /// </summary>
    private void UpdateLinkedRecord(int number)
    {
        var updated = _records!.Update(_recordId!.Value, CreateRecordDto());

        if (!updated.IsSuccess || updated.Result is null)
        {
            RecordUpdateError = updated.Message ?? Strings.ProtectorDialog_RecordNotUpdated;
            return;
        }

        UpdatedRecord = updated.Result;

        var synced = _repository.UpdateFromRecord(updated.Result, number, RemoveProtectionAreas);

        if (!synced.IsSuccess || synced.Result is null)
        {
            LinkedUpdateError = synced.Message ?? Strings.ProtectorDialog_LinkedNotUpdated;
            return;
        }

        LinkedUpdatedCount = synced.Result.UpdatedCount;
        DeletedAreaCount += synced.Result.DeletedAreaCount;
    }

    private LightningProtectorRecordDto CreateRecordDto() => new()
    {
        Title = Title,
        Type = SelectedTypeName,
        HeightM = ParseNumber(HeightText),
        Description = Description,
    };

    private (LightningProtectorBlockData? Saved, string Message) Insert()
    {
        OperationResult<LightningProtectorBlockData> result = _repository.Insert(new LightningProtectorInsertDto
        {
            Position = GetInsertPosition(),
            Name = Name,
            Title = Title,
            Type = SelectedTypeName,
            HeightM = ParseNumber(HeightText),
            BaseHeightM = ParseOptionalNumber(BaseHeightText),
            Description = Description,
        });

        return (result.IsSuccess ? result.Result : null, result.Message ?? "");
    }

    private (LightningProtectorBlockData? Saved, string Message) Update(int number)
    {
        OperationResult<LightningProtectorUpdateResult> result = _repository.Update(number, new LightningProtectorBlockUpdateDto
        {
            Name = Name,
            Title = Title,
            Type = SelectedTypeName,
            HeightM = ParseNumber(HeightText),
            BaseHeightM = ParseOptionalNumber(BaseHeightText),
            Description = Description,
            IsActive = IsActive,
        }, RemoveProtectionAreas);

        if (!result.IsSuccess || result.Result is null)
            return (null, result.Message ?? "");

        DeletedAreaCount = result.Result.DeletedAreaCount;

        return (result.Result.Data, result.Message ?? "");
    }

    private string SelectedTypeName => SelectedType == NoType ? "" : SelectedType.Name;

    private void RequestPick()
    {
        IsPickRequested = true;
        CloseRequested?.Invoke(this, false);
    }

    /// <summary>
    /// Updates the error of every field and the shared coordinate error; true when the form is valid.
    /// The coordinates are marked on both boxes, while their message goes to the bottom of the form;
    /// in edit mode they cannot be changed and are not validated.
    /// </summary>
    private bool Validate()
    {
        SetError(nameof(Name), ValidateTextLength(Name, MaxNameLength, Strings.ProtectorDialog_NameField));
        SetError(nameof(Title), ValidateTextLength(Title, MaxTitleLength, Strings.ProtectorDialog_TitleField)
            ?? (IsTitleRequired && string.IsNullOrWhiteSpace(Title) ? Strings.ProtectorDialog_TitleRequiredForTemplate : null));
        SetError(nameof(Description), ValidateTextLength(Description, MaxDescriptionLength, Strings.ProtectorDialog_DescriptionField));
        SetError(nameof(HeightText), ValidateHeight(HeightText));
        SetError(nameof(BaseHeightText), ValidateOptionalNumber(BaseHeightText, Strings.ProtectorDialog_BaseHeightNotNumber));

        var positionError = IsEditMode ? "" : ValidatePosition(XText, YText) ?? "";
        SetError(nameof(XText), positionError);
        SetError(nameof(YText), positionError);
        SetFormError(positionError);

        return !HasErrors;
    }

    private static string? ValidateHeight(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Strings.ProtectorDialog_HeightRequired;

        if (!TryParseNumber(text, out double height))
            return Strings.ProtectorDialog_HeightNotNumber;

        if (height <= 0)
            return Strings.ProtectorDialog_HeightNotPositive;

        return height > LightningProtectorBlockService.MaxProtectorHeight
            ? string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_HeightTooLarge, LightningProtectorBlockService.MaxProtectorHeight)
            : null;
    }

    private static string? ValidateOptionalNumber(string text, string error) =>
        string.IsNullOrWhiteSpace(text) || TryParseNumber(text, out _) ? null : error;

    private static string? ValidateTextLength(string text, int maxLength, string fieldName)
    {
        var length = (text ?? "").Trim().Length;

        return length > maxLength
            ? string.Format(CultureInfo.InvariantCulture, Strings.ProtectorDialog_TextTooLong, fieldName, maxLength, length)
            : null;
    }

    private static string? ValidatePosition(string xText, string yText)
    {
        if (string.IsNullOrWhiteSpace(xText) || string.IsNullOrWhiteSpace(yText))
            return Strings.ProtectorDialog_PositionRequired;

        return TryParseNumber(xText, out _) && TryParseNumber(yText, out _) ? null : Strings.ProtectorDialog_PositionNotNumbers;
    }

    private void SetInput(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref field, value ?? "", propertyName) && _showErrors)
            Validate();
    }

    private void SetSaveAsTemplate(bool value)
    {
        if (!SetProperty(ref _saveAsTemplate, value, nameof(SaveAsTemplate)))
            return;

        OnPropertyChanged(nameof(IsTitleRequired));

        if (_showErrors)
            Validate();
    }

    private void SetUpdateRecord(bool value)
    {
        if (!SetProperty(ref _updateRecord, value, nameof(UpdateRecord)))
            return;

        OnPropertyChanged(nameof(IsTitleRequired));

        if (_showErrors)
            Validate();
    }

    private void SetFormError(string error)
    {
        if (_formError == error)
            return;

        _formError = error;
        OnErrorMessageChanged();
    }

    private void SetOutcome(string message)
    {
        if (_outcomeMessage == message)
            return;

        _outcomeMessage = message;
        OnErrorMessageChanged();
    }

    private void OnErrorMessageChanged()
    {
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasErrorMessage));
    }

    private Point3D GetInsertPosition()
    {
        if (_pickedPosition is not null
            && XText == LightningProtectorItemViewModel.FormatCoordinate(_pickedPosition.X, _coordinateDecimals)
            && YText == LightningProtectorItemViewModel.FormatCoordinate(_pickedPosition.Y, _coordinateDecimals))
            return _pickedPosition;

        return new Point3D(ParseNumber(XText), ParseNumber(YText));
    }

    private static double ParseNumber(string text) => TryParseNumber(text, out var value) ? value : 0;

    private static double? ParseOptionalNumber(string text) => string.IsNullOrWhiteSpace(text) ? null : ParseNumber(text);

    private static LightningProtectorTypeOption LocalizeType(LightningProtectorTypeOption type) =>
        new(type.Name, DisplayTexts.ProtectorTypeDescription(type), DisplayTexts.ProtectorType(type.Name));
}
