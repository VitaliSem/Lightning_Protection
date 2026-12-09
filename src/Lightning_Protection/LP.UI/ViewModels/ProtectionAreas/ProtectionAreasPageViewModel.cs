using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>The protection areas page: the areas built in the drawing, checked and deleted together.</summary>
public class ProtectionAreasPageViewModel : PageViewModel
{
    private readonly IProtectionAreaRepository _repository;
    private readonly IDialogService _dialogService;

    private string _statusMessage = "";
    private bool _isStatusLoadError;

    public ProtectionAreasPageViewModel(IProtectionAreaRepository repository, IDialogService dialogService)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

        DeleteCommand = new RelayCommand(Delete, () => HasSelection);
        ClearSelectionCommand = new RelayCommand(() => SetAllChecked(false), () => HasSelection);
        ToggleCommand = new RelayCommand<ProtectionAreaItemViewModel>(item => item.IsChecked = !item.IsChecked);
    }

    public override string Title => Strings.Areas_Title;

    public override string Subtitle => string.Format(CultureInfo.InvariantCulture, Strings.Areas_Subtitle, Items.Count);

    public override string IconData => "M8,2 V9";

    public override string IconDashedData => "M8,3.5 A5.5,5.5 0 1 1 7.99,3.5";

    public override string Section => "ProtectionAreas";

    public override bool HasSectionCaption => false;

    /// <summary>
    /// Reloads the areas from the repository, keeping the checks of the areas still there.
    /// A failed load empties the list and reports its message.
    /// </summary>
    public override void Refresh()
    {
        var checkedIds = new HashSet<string>(Items.Where(i => i.IsChecked).Select(i => i.Id));

        OperationResult<IReadOnlyList<ProtectionAreaListEntry>> loaded = _repository.GetAll();

        Items.Clear();

        if (loaded.IsSuccess)
        {
            foreach (ProtectionAreaListEntry entry in loaded.Result ?? [])
            {
                var item = new ProtectionAreaItemViewModel(entry, OnCheckedChanged);
                item.Restore(checkedIds.Contains(item.Id));
                Items.Add(item);
            }

            if (_isStatusLoadError)
                SetStatus("", isLoadError: false);
        }
        else
        {
            SetStatus(loaded.Message ?? "", isLoadError: true);
        }

        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(IsEmpty));
        OnCheckedChanged();
    }

    public ObservableCollection<ProtectionAreaItemViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public string CountText => string.Format(CultureInfo.InvariantCulture, Strings.Areas_Count, Items.Count);

    public int SelectedCount => Items.Count(i => i.IsChecked);

    public bool HasSelection => SelectedCount > 0;

    public string SelectedOfTotalText => string.Format(CultureInfo.InvariantCulture, Strings.Areas_SelectedOfTotal, SelectedCount, Items.Count);

    public string DeleteText => HasSelection
        ? string.Format(CultureInfo.InvariantCulture, Strings.Areas_DeleteSelectedCount, SelectedCount)
        : Strings.Areas_DeleteSelected;

    public bool? AllChecked
    {
        get
        {
            var selected = SelectedCount;

            return selected == 0 ? false : selected == Items.Count ? true : null;
        }
        set => SetAllChecked(value == true || AllChecked is null);
    }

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

    public ICommand DeleteCommand { get; }

    public ICommand ClearSelectionCommand { get; }

    public ICommand ToggleCommand { get; }

    private void SetAllChecked(bool isChecked)
    {
        foreach (ProtectionAreaItemViewModel item in Items)
            item.Restore(isChecked);

        OnCheckedChanged();
    }

    private void OnCheckedChanged()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectedOfTotalText));
        OnPropertyChanged(nameof(DeleteText));
        OnPropertyChanged(nameof(AllChecked));
    }

    private void Delete()
    {
        var selectedIds = Items.Where(i => i.IsChecked).Select(i => i.Id).ToList();

        if (selectedIds.Count == 0)
            return;

        var confirmation = new DeleteAreasConfirmationViewModel(selectedIds);

        if (!_dialogService.ConfirmDeleteAreas(confirmation))
            return;

        OperationResult<int> deleted = _repository.Delete(confirmation.AreaIds);

        Refresh();

        if (!_isStatusLoadError)
            SetStatus(deleted.IsSuccess
                ? string.Format(CultureInfo.InvariantCulture, Strings.Areas_Deleted, deleted.Result)
                : deleted.Message ?? "", isLoadError: false);
    }

    private void SetStatus(string message, bool isLoadError)
    {
        StatusMessage = message;
        _isStatusLoadError = isLoadError;
    }
}
