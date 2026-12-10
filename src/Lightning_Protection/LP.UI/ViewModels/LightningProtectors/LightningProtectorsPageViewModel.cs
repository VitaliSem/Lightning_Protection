using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;

namespace LP.UI.ViewModels.LightningProtectors;

public class LightningProtectorsPageViewModel : PageViewModel
{
    private readonly ILightningProtectorRepository _repository;
    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly IDialogService _dialogService;

    private LightningProtectorItemViewModel? _selectedItem;
    private string _statusMessage = "";
    private bool _isStatusLoadError;
    private int _coordinateDecimals = DrawingPrecision.Max;

    public LightningProtectorsPageViewModel(
        ILightningProtectorRepository repository, IDrawingSettingsRepository drawingSettings, IDialogService dialogService)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

        AddCommand = new RelayCommand(Add);
        EditCommand = new RelayCommand(Edit, () => SelectedItem is not null);
        DeleteCommand = new RelayCommand(Delete, () => SelectedItem is not null);
        ToggleActiveCommand = new RelayCommand(ToggleActive, () => SelectedItem is not null);
        FocusCommand = new RelayCommand<LightningProtectorItemViewModel>(Focus);
    }

    public override string Title => Strings.Protectors_Title;

    public override string Subtitle => Summary;

    public override string IconData => "M8,2 V14 M2,14 L8,4 L14,14";

    /// <summary>
    /// Reloads the list from the repository, keeping the selected protector when it is still there.
    /// A failed load empties the list and reports its message.
    /// </summary>
    public override void Refresh()
    {
        int? selectedNumber = SelectedItem?.Number;

        _coordinateDecimals = LoadCoordinateDecimals();

        OperationResult<IReadOnlyList<LightningProtectorListEntry>> loaded = _repository.GetAll();

        Items.Clear();

        if (loaded.IsSuccess)
        {
            foreach (LightningProtectorListEntry entry in loaded.Result ?? [])
                Items.Add(new LightningProtectorItemViewModel(entry, _coordinateDecimals));

            if (_isStatusLoadError)
                SetStatus("", isLoadError: false);
        }
        else
        {
            SetStatus(loaded.Message ?? "", isLoadError: true);
        }

        SelectedItem = Items.FirstOrDefault(i => i.Number == selectedNumber);

        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(IsEmpty));
    }

    public ObservableCollection<LightningProtectorItemViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public LightningProtectorItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (!SetProperty(ref _selectedItem, value))
                return;

            OnPropertyChanged(nameof(SelectedText));
            OnPropertyChanged(nameof(IsSelectedActive));
            OnPropertyChanged(nameof(ToggleText));
        }
    }

    public string Summary =>
        string.Format(CultureInfo.InvariantCulture, Strings.Protectors_Summary, Items.Count, Items.Count(i => i.IsActive));

    public string SelectedText => SelectedItem?.DisplayName ?? Strings.Protectors_SelectedNone;

    public bool IsSelectedActive => SelectedItem?.IsActive ?? false;

    public string ToggleText => SelectedItem is null ? Strings.Protectors_ToggleStatus : SelectedItem.StatusText;

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatus));
        }
    }

    public bool HasStatus => StatusMessage.Length > 0;

    public ICommand AddCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand ToggleActiveCommand { get; }

    public ICommand FocusCommand { get; }

    private void Add()
    {
        var nextNumber = ProtectorNumberHelper.GetNextNumber(
            Items.Select(i => i.Number.ToString(CultureInfo.InvariantCulture)));

        var dialog = new LightningProtectorDialogViewModel(_repository, nextNumber, _coordinateDecimals);

        if (_dialogService.ShowLightningProtectorDialog(dialog) && dialog.Saved is not null)
            ReloadAndReport(dialog.Saved.Number, Strings.Protectors_Inserted);
    }

    private void Edit()
    {
        if (SelectedItem is null)
            return;

        var dialog = new LightningProtectorDialogViewModel(_repository, SelectedItem.Entry, _coordinateDecimals);

        if (_dialogService.ShowLightningProtectorDialog(dialog) && dialog.Saved is not null)
            ReloadAndReport(dialog.Saved.Number, Strings.Protectors_Updated + FormatAreasDeleted(dialog.DeletedAreaCount));
    }

    private void Delete()
    {
        if (SelectedItem is null)
            return;

        var confirmation = new DeleteConfirmationViewModel(SelectedItem);

        if (!_dialogService.ConfirmDelete(confirmation))
            return;

        OperationResult<int> deleted = _repository.Delete(confirmation.Number);

        Refresh();

        if (!_isStatusLoadError)
            SetStatus(deleted.IsSuccess
                ? string.Format(CultureInfo.InvariantCulture, Strings.Protectors_Deleted, confirmation.Number) + FormatAreasDeleted(deleted.Result)
                : deleted.Message ?? "", isLoadError: false);
    }

    private int LoadCoordinateDecimals()
    {
        OperationResult<int> precision = _drawingSettings.GetPrecision();

        return precision.IsSuccess
            ? Math.Min(Math.Max(precision.Result, DrawingPrecision.Min), DrawingPrecision.Max)
            : DrawingPrecision.Max;
    }

    private static string FormatAreasDeleted(int count) =>
        count > 0 ? string.Format(CultureInfo.InvariantCulture, Strings.Protectors_AreasDeleted, count) : "";

    private void ToggleActive()
    {
        if (SelectedItem is null)
            return;

        int number = SelectedItem.Number;

        OperationResult<bool> toggled = _repository.ToggleActive(number);

        Refresh();

        if (!_isStatusLoadError)
            SetStatus(toggled.IsSuccess
                ? string.Format(CultureInfo.InvariantCulture, toggled.Result ? Strings.Protectors_Activated : Strings.Protectors_Deactivated, number)
                : toggled.Message ?? "", isLoadError: false);
    }

    private void ReloadAndReport(int number, string message)
    {
        Refresh();
        SelectedItem = Items.FirstOrDefault(i => i.Number == number);

        if (!_isStatusLoadError)
            SetStatus(string.Format(CultureInfo.InvariantCulture, message, number), isLoadError: false);
    }

    private void Focus(LightningProtectorItemViewModel item)
    {
        SelectedItem = item;

        OperationResult<string> focused = _repository.Focus(item.Number);

        SetStatus(focused.Message ?? "", isLoadError: false);
    }

    private void SetStatus(string message, bool isLoadError)
    {
        StatusMessage = message;
        _isStatusLoadError = isLoadError;
    }
}
