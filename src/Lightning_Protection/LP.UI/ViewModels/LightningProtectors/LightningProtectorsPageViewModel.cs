using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Infrastructure;
using LP.UI.Services;

namespace LP.UI.ViewModels.LightningProtectors;

public class LightningProtectorsPageViewModel : PageViewModel
{
    private const string InsertedMessage = "Lightning protector #{0} added to the drawing.";
    private const string UpdatedMessage = "Lightning protector #{0} updated.";
    private const string DeletedMessage = "Lightning protector #{0} deleted.";
    private const string AreasDeletedMessage = " Protection areas deleted: {0}.";
    private const string ActivatedMessage = "Lightning protector #{0} is now active.";
    private const string DeactivatedMessage = "Lightning protector #{0} is now inactive.";

    private readonly ILightningProtectorRepository _repository;
    private readonly IDialogService _dialogService;

    private LightningProtectorItemViewModel? _selectedItem;
    private string _statusMessage = "";
    private bool _isStatusLoadError;

    public LightningProtectorsPageViewModel(ILightningProtectorRepository repository, IDialogService dialogService)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

        AddCommand = new RelayCommand(Add);
        EditCommand = new RelayCommand(Edit, () => SelectedItem is not null);
        DeleteCommand = new RelayCommand(Delete, () => SelectedItem is not null);
        ToggleActiveCommand = new RelayCommand(ToggleActive, () => SelectedItem is not null);
        FocusCommand = new RelayCommand<LightningProtectorItemViewModel>(Focus);
    }

    public override string Title => "Lightning protectors";

    public override string Subtitle => Summary;

    public override string IconData => "M8,2 V14 M2,14 L8,4 L14,14";

    /// <summary>
    /// Reloads the list from the repository, keeping the selected protector when it is still there.
    /// A failed load empties the list and reports its message.
    /// </summary>
    public override void Refresh()
    {
        int? selectedNumber = SelectedItem?.Number;

        OperationResult<IReadOnlyList<LightningProtectorListEntry>> loaded = _repository.GetAll();

        Items.Clear();

        if (loaded.IsSuccess)
        {
            foreach (LightningProtectorListEntry entry in loaded.Result ?? [])
                Items.Add(new LightningProtectorItemViewModel(entry));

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
        string.Format(CultureInfo.InvariantCulture, "{0} total · {1} active", Items.Count, Items.Count(i => i.IsActive));

    public string SelectedText => SelectedItem?.DisplayName ?? "none";

    public bool IsSelectedActive => SelectedItem?.IsActive ?? false;

    public string ToggleText => SelectedItem is null ? "Status" : SelectedItem.StatusText;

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

        var dialog = new LightningProtectorDialogViewModel(_repository, nextNumber);

        if (_dialogService.ShowLightningProtectorDialog(dialog) && dialog.Saved is not null)
            ReloadAndReport(dialog.Saved.Number, InsertedMessage);
    }

    private void Edit()
    {
        if (SelectedItem is null)
            return;

        var dialog = new LightningProtectorDialogViewModel(_repository, SelectedItem.Entry);

        if (_dialogService.ShowLightningProtectorDialog(dialog) && dialog.Saved is not null)
            ReloadAndReport(dialog.Saved.Number, UpdatedMessage + FormatAreasDeleted(dialog.DeletedAreaCount));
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
                ? string.Format(CultureInfo.InvariantCulture, DeletedMessage, confirmation.Number) + FormatAreasDeleted(deleted.Result)
                : deleted.Message ?? "", isLoadError: false);
    }

    private static string FormatAreasDeleted(int count) =>
        count > 0 ? string.Format(CultureInfo.InvariantCulture, AreasDeletedMessage, count) : "";

    private void ToggleActive()
    {
        if (SelectedItem is null)
            return;

        int number = SelectedItem.Number;

        OperationResult<bool> toggled = _repository.ToggleActive(number);

        Refresh();

        if (!_isStatusLoadError)
            SetStatus(toggled.IsSuccess
                ? string.Format(CultureInfo.InvariantCulture, toggled.Result ? ActivatedMessage : DeactivatedMessage, number)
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
