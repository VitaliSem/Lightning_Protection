using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.UI.Infrastructure;

namespace LP.UI.ViewModels.LightningProtectors;

/// <summary>
/// The add and edit dialog: collects the protector values, validates them and inserts a new protector
/// or updates the edited one through the repository.
/// </summary>
public class LightningProtectorDialogViewModel : ValidatableViewModel
{
    private const string NumberHint = "Number #{0} is assigned automatically.";
    private const string EditTitle = "Edit lightning protector — {0}";
    private const string AddPositionHint = "World coordinates of the current space (model space or the current layout).";
    private const string EditPositionHint = "The position cannot be changed in edit mode.";
    private const string PaperSpacePositionHint = "Paper-space coordinates (layout \"{0}\"). ";
    private const string UnknownTypeDescription = "Type stored on the drawing; it is not in the list of types.";

    private readonly ILightningProtectorRepository _repository;
    private readonly int? _editedNumber;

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

    // Shown together in the box at the bottom of the form: the error shared by several fields
    // (the coordinates) and the outcome of a failed save or pick.
    private string _formError = "";
    private string _outcomeMessage = "";

    // Errors are shown from the first confirmation on and then follow every change.
    private bool _showErrors;

    public LightningProtectorDialogViewModel(ILightningProtectorRepository repository, int nextNumber)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        WindowTitle = "Add lightning protector";
        NumberHintText = string.Format(CultureInfo.InvariantCulture, NumberHint, nextNumber);
        PositionHintText = AddPositionHint;
        Types = [NoType, .. LightningProtectorTypeOption.All];

        ConfirmCommand = new RelayCommand(Confirm);
        PickCommand = new RelayCommand(RequestPick, () => IsAddMode);
    }

    /// <summary>Opens the dialog in edit mode, filled with the current values of the protector.</summary>
    public LightningProtectorDialogViewModel(ILightningProtectorRepository repository, LightningProtectorListEntry entry)
        : this(repository, (entry ?? throw new ArgumentNullException(nameof(entry))).Data.Number)
    {
        LightningProtectorBlockData data = entry.Data;
        var numberText = "#" + data.Number.ToString(CultureInfo.InvariantCulture);

        _editedNumber = data.Number;
        WindowTitle = string.Format(CultureInfo.InvariantCulture, EditTitle,
            string.IsNullOrWhiteSpace(data.Name) ? numberText : $"{numberText} {data.Name}");
        NumberHintText = string.Format(CultureInfo.InvariantCulture, NumberHint, data.Number);
        PositionHintText = string.IsNullOrEmpty(entry.LayoutName)
            ? EditPositionHint
            : string.Format(CultureInfo.InvariantCulture, PaperSpacePositionHint, entry.LayoutName) + EditPositionHint;

        _name = data.Name ?? "";
        _title = data.Title ?? "";
        _heightText = FormatNumber(data.HeightM);
        _baseHeightText = data.BaseHeightM.HasValue ? FormatNumber(data.BaseHeightM.Value) : "";
        _xText = LightningProtectorItemViewModel.FormatCoordinate(entry.Position?.X ?? 0);
        _yText = LightningProtectorItemViewModel.FormatCoordinate(entry.Position?.Y ?? 0);
        _description = data.Description ?? "";
        _isActive = data.IsActive;

        var type = (data.Type ?? "").Trim();

        if (type.Length == 0)
            return;

        LightningProtectorTypeOption? known = LightningProtectorTypeOption.All
            .FirstOrDefault(t => string.Equals(t.Name, type, StringComparison.OrdinalIgnoreCase));

        if (known is null)
        {
            known = new LightningProtectorTypeOption(type, UnknownTypeDescription);
            Types = [NoType, known, .. LightningProtectorTypeOption.All];
        }

        _selectedType = known;
    }

    public event EventHandler<bool>? CloseRequested;

    public bool IsEditMode => _editedNumber.HasValue;

    public bool IsAddMode => !IsEditMode;

    public string WindowTitle { get; }

    public string ConfirmText => IsEditMode ? "Save" : "Add";

    public string NumberHintText { get; }

    public string PositionHintText { get; }

    public int MaxNameLength => LightningProtectorBlockService.MaxNameLength;

    public int MaxTitleLength => LightningProtectorBlockService.MaxTitleLength;

    public int MaxDescriptionLength => LightningProtectorBlockService.MaxDescriptionLength;

    public static LightningProtectorTypeOption NoType { get; } =
        new("None", "No type: the type of the lightning protector stays empty.");

    public IReadOnlyList<LightningProtectorTypeOption> Types { get; }

    public string Name { get => _name; set => SetInput(ref _name, value); }

    public string Title { get => _title; set => SetInput(ref _title, value); }

    // Optional: None is selected by default, and the selector never goes back to no selection.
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

    // Saving templates to the database comes in a follow-up task.
    public bool SaveAsTemplate => false;

    public bool CanSaveAsTemplate => false;

    public string ErrorMessage =>
        string.Join("\n", new[] { _formError, _outcomeMessage }.Where(m => m.Length > 0));

    public bool HasErrorMessage => ErrorMessage.Length > 0;

    public bool IsPickRequested { get; private set; }

    public LightningProtectorBlockData? Saved { get; private set; }

    public int DeletedAreaCount { get; private set; }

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
        XText = LightningProtectorItemViewModel.FormatCoordinate(picked.Result.X);
        YText = LightningProtectorItemViewModel.FormatCoordinate(picked.Result.Y);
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
                : IsEditMode ? "The lightning protector was not updated."
                : "The lightning protector was not added.");
            return;
        }

        Saved = saved;
        CloseRequested?.Invoke(this, true);
    }

    private (LightningProtectorBlockData? Saved, string Message) Insert()
    {
        OperationResult<LightningProtectorBlockData> result = _repository.Insert(new LightningProtectorInsertDto
        {
            Position = new Point3D(ParseNumber(XText), ParseNumber(YText)),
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
        SetError(nameof(Name), LightningProtectorBlockService.ValidateTextLength(Name, MaxNameLength, "Name"));
        SetError(nameof(Title), LightningProtectorBlockService.ValidateTextLength(Title, MaxTitleLength, "Title"));
        SetError(nameof(Description), LightningProtectorBlockService.ValidateTextLength(Description, MaxDescriptionLength, "Description"));
        SetError(nameof(HeightText), ValidateHeight(HeightText));
        SetError(nameof(BaseHeightText), ValidateOptionalNumber(BaseHeightText, "The base height"));

        var positionError = IsEditMode ? "" : ValidatePosition(XText, YText) ?? "";
        SetError(nameof(XText), positionError);
        SetError(nameof(YText), positionError);
        SetFormError(positionError);

        return !HasErrors;
    }

    private static string? ValidateHeight(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "Enter the height.";

        if (!TryParseNumber(text, out double height))
            return "The height must be a number.";

        if (height <= 0)
            return "The height must be greater than 0 m.";

        return height > LightningProtectorBlockService.MaxProtectorHeight
            ? string.Format(CultureInfo.InvariantCulture, "The height must not exceed {0} m.", LightningProtectorBlockService.MaxProtectorHeight)
            : null;
    }

    private static string? ValidateOptionalNumber(string text, string fieldName) =>
        string.IsNullOrWhiteSpace(text) || TryParseNumber(text, out _) ? null : fieldName + " must be a number.";

    private static string? ValidatePosition(string xText, string yText)
    {
        if (string.IsNullOrWhiteSpace(xText) || string.IsNullOrWhiteSpace(yText))
            return "Enter X and Y or pick the position on the drawing.";

        return TryParseNumber(xText, out _) && TryParseNumber(yText, out _) ? null : "X and Y must be numbers.";
    }

    private void SetInput(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref field, value ?? "", propertyName) && _showErrors)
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

    private static double ParseNumber(string text) => TryParseNumber(text, out var value) ? value : 0;

    private static double? ParseOptionalNumber(string text) => string.IsNullOrWhiteSpace(text) ? null : ParseNumber(text);

    private static string FormatNumber(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
