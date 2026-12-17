using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.Settings.Tabs;

/// <summary>
/// The Drawing tab: the scale, units, precision and text style of the active drawing, kept in the drawing itself and never
/// in the settings files; they have no defaults.
/// </summary>
public class DrawingSettingsViewModel : ObservableObject
{
    private const double PreviewValue = 1250.4;

    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly Action _changed;

    private string? _savedScale;
    private string? _selectedScale;
    private string? _savedUnits;
    private DrawingUnitOptionViewModel? _selectedUnits;
    private string? _unsupportedUnitsName;
    private int? _savedPrecision;
    private string _precisionText = "";
    private int? _unsupportedPrecision;
    private string? _savedTextStyle;
    private DrawingTextStyleOptionViewModel? _selectedTextStyle;
    private string? _drawingFailure;

    public DrawingSettingsViewModel(IDrawingSettingsRepository drawingSettings, Action changed)
    {
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _changed = changed;

        DecreasePrecisionCommand = new RelayCommand(() => StepPrecision(-1), () => HasDrawing);
        IncreasePrecisionCommand = new RelayCommand(() => StepPrecision(1), () => HasDrawing);
    }

    // The annotation scales of the active drawing, in the drawing's order.
    public ObservableCollection<string> Scales { get; } = [];

    public string? SelectedScale
    {
        get => _selectedScale;
        set
        {
            // The list clears the selection while its scales are replaced.
            if (value is null || !SetProperty(ref _selectedScale, value))
                return;

            _changed();
        }
    }

    // The units offered for the drawing: exactly mm, cm and m.
    public IReadOnlyList<DrawingUnitOptionViewModel> Units { get; } =
        DrawingUnitOption.All.Select(u => new DrawingUnitOptionViewModel(u)).ToList();

    // None while the drawing uses a unit that is not offered.
    public DrawingUnitOptionViewModel? SelectedUnits
    {
        get => _selectedUnits;
        set
        {
            // The list clears the selection while the drawing's units are not offered.
            if (value is null || !SetProperty(ref _selectedUnits, value))
                return;

            _changed();
        }
    }

    public bool HasUnsupportedUnits => _unsupportedUnitsName is not null;

    public string UnsupportedUnitsWarning => _unsupportedUnitsName is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedUnitsWarning, _unsupportedUnitsName);

    // The decimal places of the drawing's linear units as typed; empty while the drawing's own are not supported.
    public string PrecisionText
    {
        get => _precisionText;
        set
        {
            if (!SetProperty(ref _precisionText, value ?? ""))
                return;

            OnPrecisionChanged();
            _changed();
        }
    }

    public bool HasPrecisionError =>
        HasDrawing && !TryGetDraftPrecision(out _) && !(_unsupportedPrecision is not null && _precisionText.Trim().Length == 0);

    public string PrecisionError => HasPrecisionError
        ? string.Format(CultureInfo.InvariantCulture, Strings.Settings_PrecisionInvalid, DrawingPrecision.Min, DrawingPrecision.Max)
        : "";

    public bool HasUnsupportedPrecision => _unsupportedPrecision is not null;

    public string UnsupportedPrecisionWarning => _unsupportedPrecision is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_UnsupportedPrecisionWarning,
            _unsupportedPrecision, DrawingPrecision.Min, DrawingPrecision.Max);

    // A sample coordinate with the typed precision, or the drawing's own while the typed one is not valid.
    public string PrecisionPreview => string.Format(CultureInfo.InvariantCulture, Strings.Settings_PrecisionPreview,
        LightningProtectorItemViewModel.FormatCoordinate(PreviewValue,
            TryGetDraftPrecision(out var precision) ? precision : _savedPrecision ?? DrawingPrecision.Max));

    // The text styles of the active drawing, in the drawing's order.
    public ObservableCollection<DrawingTextStyleOptionViewModel> TextStyles { get; } = [];

    public DrawingTextStyleOptionViewModel? SelectedTextStyle
    {
        get => _selectedTextStyle;
        set
        {
            // The list clears the selection while its styles are replaced.
            if (value is null || !SetProperty(ref _selectedTextStyle, value))
                return;

            _changed();
        }
    }

    public bool HasDrawing => _savedScale is not null;

    // Why the drawing settings could not be read, e.g. no drawing is open.
    public string DrawingWarningMessage => _drawingFailure is null
        ? ""
        : string.Format(CultureInfo.InvariantCulture, Strings.Settings_DrawingLoadWarning, _drawingFailure);

    public bool HasDrawingWarning => _drawingFailure is not null;

    public bool IsDirty => IsScaleDirty || IsUnitsDirty || IsPrecisionDirty || IsTextStyleDirty;

    public ICommand DecreasePrecisionCommand { get; }

    public ICommand IncreasePrecisionCommand { get; }

    private bool IsScaleDirty => HasDrawing && !string.Equals(SelectedScale, _savedScale, StringComparison.Ordinal);

    private bool IsUnitsDirty =>
        HasDrawing && SelectedUnits is not null && !string.Equals(SelectedUnits.Code, _savedUnits, StringComparison.Ordinal);

    private bool IsPrecisionDirty => HasDrawing && TryGetDraftPrecision(out var precision) && precision != _savedPrecision;

    private bool IsTextStyleDirty =>
        HasDrawing && SelectedTextStyle is not null && !string.Equals(SelectedTextStyle.Name, _savedTextStyle, StringComparison.Ordinal);

    /// <summary>
    /// Writes the changed scale, units, precision and text style to the drawing, in that order; a change that is set stays
    /// set when the next one fails, and the failure message is returned.
    /// </summary>
    public OperationResult<bool> Apply()
    {
        if (IsScaleDirty)
        {
            OperationResult<string> set = _drawingSettings.SetCurrentScale(SelectedScale!);

            if (!set.IsSuccess)
                return OperationResult<bool>.Fail(set.Message ?? "");

            _savedScale = SelectedScale;
        }

        if (IsUnitsDirty)
        {
            OperationResult<string> set = _drawingSettings.SetUnits(SelectedUnits!.Code);

            if (!set.IsSuccess)
                return OperationResult<bool>.Fail(set.Message ?? "");

            _savedUnits = SelectedUnits.Code;
            _unsupportedUnitsName = null;
            OnPropertyChanged(nameof(HasUnsupportedUnits));
            OnPropertyChanged(nameof(UnsupportedUnitsWarning));
        }

        if (IsPrecisionDirty && TryGetDraftPrecision(out var precision))
        {
            OperationResult<int> set = _drawingSettings.SetPrecision(precision);

            if (!set.IsSuccess)
                return OperationResult<bool>.Fail(set.Message ?? "");

            _savedPrecision = set.Result;
            _unsupportedPrecision = null;
            OnPrecisionChanged();
        }

        if (IsTextStyleDirty)
        {
            OperationResult<string> set = _drawingSettings.SetTextStyle(SelectedTextStyle!.Name);

            if (!set.IsSuccess)
                return OperationResult<bool>.Fail(set.Message ?? "");

            _savedTextStyle = SelectedTextStyle.Name;
            MarkCurrentTextStyle();
        }

        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// Reads the scales, units, precision and text styles of the active drawing. An unsaved scale or text style stays
    /// selected while the drawing still has it and an unsaved unit and precision stay, otherwise the drawing's own are
    /// selected; units that are not offered select none and a precision out of the supported range leaves the field empty.
    /// </summary>
    public void Load()
    {
        var draftScale = IsScaleDirty ? _selectedScale : null;
        var draftUnits = IsUnitsDirty ? _selectedUnits : null;
        var draftPrecision = IsPrecisionDirty ? _precisionText : null;
        var draftTextStyle = IsTextStyleDirty ? _selectedTextStyle?.Name : null;
        var scales = _drawingSettings.GetScales();
        var units = scales.IsSuccess && scales.Result is not null ? _drawingSettings.GetUnits() : null;
        var precision = units is not null && units.IsSuccess && units.Result is not null ? _drawingSettings.GetPrecision() : null;
        var textStyles = precision is not null && precision.IsSuccess ? _drawingSettings.GetTextStyles() : null;

        if (!scales.IsSuccess || scales.Result is null || units is null || !units.IsSuccess || units.Result is null
            || precision is null || !precision.IsSuccess || textStyles is null || !textStyles.IsSuccess || textStyles.Result is null)
        {
            Scales.Clear();
            TextStyles.Clear();
            _savedScale = null;
            _selectedScale = null;
            _savedUnits = null;
            _selectedUnits = null;
            _unsupportedUnitsName = null;
            _savedPrecision = null;
            _precisionText = "";
            _unsupportedPrecision = null;
            _savedTextStyle = null;
            _selectedTextStyle = null;
            _drawingFailure = (units is null ? scales.Message
                : precision is null ? units.Message
                : textStyles is null ? precision.Message
                : textStyles.Message) ?? "";
        }
        else
        {
            if (!Scales.SequenceEqual(scales.Result.Names))
            {
                Scales.Clear();

                foreach (var name in scales.Result.Names)
                    Scales.Add(name);
            }

            _savedScale = scales.Result.Current;
            _selectedScale = draftScale is not null && Scales.Contains(draftScale) ? draftScale : _savedScale;

            var savedUnits = Units.FirstOrDefault(u => string.Equals(u.Code, units.Result.Current, StringComparison.OrdinalIgnoreCase));
            _savedUnits = savedUnits?.Code;
            _selectedUnits = draftUnits ?? savedUnits;
            _unsupportedUnitsName = savedUnits is null ? units.Result.Name ?? "" : null;

            var isPrecisionSupported = DrawingPrecision.IsSupported(precision.Result);
            _savedPrecision = isPrecisionSupported ? precision.Result : null;
            _unsupportedPrecision = isPrecisionSupported ? null : precision.Result;
            _precisionText = draftPrecision ?? _savedPrecision?.ToString(CultureInfo.InvariantCulture) ?? "";

            LoadTextStyles(textStyles.Result.Styles);
            _savedTextStyle = textStyles.Result.Current;
            MarkCurrentTextStyle();
            _selectedTextStyle = FindTextStyle(draftTextStyle) ?? FindTextStyle(_savedTextStyle);
            _drawingFailure = null;
        }

        OnPropertyChanged(nameof(SelectedTextStyle));
        OnPropertyChanged(nameof(SelectedScale));
        OnPropertyChanged(nameof(SelectedUnits));
        OnPropertyChanged(nameof(HasUnsupportedUnits));
        OnPropertyChanged(nameof(UnsupportedUnitsWarning));
        OnPropertyChanged(nameof(PrecisionText));
        OnPrecisionChanged();
        OnPropertyChanged(nameof(HasDrawing));
        OnPropertyChanged(nameof(DrawingWarningMessage));
        OnPropertyChanged(nameof(HasDrawingWarning));
    }

    // The unit texts are read again in the new language.
    public void OnLanguageChanged()
    {
        foreach (var units in Units)
            units.OnLanguageChanged();

        foreach (var style in TextStyles)
            style.OnLanguageChanged();

        OnPropertyChanged(string.Empty);
    }

    // Steps from the typed precision, or from the drawing's unsupported one, and keeps the result in the supported range.
    private void StepPrecision(int step)
    {
        var current = int.TryParse(_precisionText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var typed)
            ? typed
            : _unsupportedPrecision ?? DrawingPrecision.Min;

        var next = Math.Min(Math.Max(current + step, DrawingPrecision.Min), DrawingPrecision.Max);
        PrecisionText = next.ToString(CultureInfo.InvariantCulture);
    }

    // The list is replaced only when the drawing's styles changed, so a refresh keeps the selection.
    private void LoadTextStyles(IReadOnlyList<DrawingTextStyle> styles)
    {
        if (TextStyles.Select(s => (s.Name, s.Font)).SequenceEqual(styles.Select(s => (s.Name ?? "", s.Font ?? ""))))
            return;

        TextStyles.Clear();

        foreach (var style in styles)
            TextStyles.Add(new DrawingTextStyleOptionViewModel(style));
    }

    private void MarkCurrentTextStyle()
    {
        foreach (var style in TextStyles)
            style.IsCurrent = string.Equals(style.Name, _savedTextStyle, StringComparison.Ordinal);
    }

    private DrawingTextStyleOptionViewModel? FindTextStyle(string? name) =>
        name is null ? null : TextStyles.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.Ordinal));

    private bool TryGetDraftPrecision(out int precision) =>
        int.TryParse(_precisionText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out precision)
        && DrawingPrecision.IsSupported(precision);

    private void OnPrecisionChanged()
    {
        OnPropertyChanged(nameof(HasPrecisionError));
        OnPropertyChanged(nameof(PrecisionError));
        OnPropertyChanged(nameof(HasUnsupportedPrecision));
        OnPropertyChanged(nameof(UnsupportedPrecisionWarning));
        OnPropertyChanged(nameof(PrecisionPreview));
    }
}
