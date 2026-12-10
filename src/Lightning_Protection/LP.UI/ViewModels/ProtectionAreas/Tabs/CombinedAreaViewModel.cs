using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas.Tabs;

/// <summary>
/// The combined rods model of a calculation method page: collects the checked protectors, hx and reliability, validates them
/// and builds one combined protection area of every pair that works as a double rod through the repository.
/// </summary>
public class CombinedAreaViewModel : ProtectionAreaModelViewModel
{
    private const int MinProtectorCount = 2;

    public CombinedAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        PickCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickProtectors), () => !IsEmpty);
        SelectAllCommand = new RelayCommand(SelectAll, () => !IsEmpty);
        ClearCommand = new RelayCommand(Clear, () => !IsEmpty);

        Refresh();
    }

    public ObservableCollection<CombinedProtectorItemViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public string SelectedCountText =>
        string.Format(CultureInfo.InvariantCulture, Strings.Combined_SelectedHeader, CheckedItems.Count);

    public ICommand PickCommand { get; }

    public ICommand SelectAllCommand { get; }

    public ICommand ClearCommand { get; }

    private List<CombinedProtectorItemViewModel> CheckedItems => Items.Where(i => i.IsChecked).ToList();

    /// <summary>
    /// Checks the protectors selected on the drawing, in addition to those already checked. The list is reloaded first,
    /// since the drawing may have changed meanwhile; selected protectors that cannot be checked are reported.
    /// </summary>
    public void PickProtectors()
    {
        OperationResult<List<int>> picked = ProtectorRepository.PickProtectors();

        if (!picked.IsSuccess)
        {
            SetErrorMessage(picked.Message ?? "");
            return;
        }

        if (!Refresh())
            return;

        var refused = new List<string>();

        foreach (var number in picked.Result ?? [])
        {
            CombinedProtectorItemViewModel? item = Items.FirstOrDefault(i => i.Number == number);

            if (item is null)
                refused.Add(string.Format(CultureInfo.InvariantCulture,
                    IsInactive(number) ? Strings.Combined_SelectedInactive : Strings.Combined_SelectedNotListed, number));
            else if (!item.IsAvailable)
                refused.Add(item.UnavailableReason);
            else
                item.Restore(true);
        }

        SetErrorMessage(refused.Count > 0 ? string.Join("\n", refused.Select(r => string.Format(CultureInfo.InvariantCulture, Strings.Combined_LeftUnchecked, r))) : "");
        OnCheckedChanged();
    }

    protected override void OnProtectorsLoaded(IReadOnlyList<LightningProtectorListEntry> entries)
    {
        Items.Clear();

        foreach (LightningProtectorListEntry entry in entries.Where(e => e.Data.IsActive))
            Items.Add(new CombinedProtectorItemViewModel(entry, OnCheckedChanged));

        OnPropertyChanged(nameof(IsEmpty));
    }

    protected override IReadOnlyList<int?> GetSelectedNumbers() => CheckedItems.Select(i => (int?)i.Number).ToList();

    protected override void RestoreSelection(IReadOnlyList<int?> numbers)
    {
        foreach (CombinedProtectorItemViewModel item in Items)
            item.Restore(numbers.Contains(item.Number));

        OnPropertyChanged(nameof(SelectedCountText));
    }

    protected override void UpdateReplaceAvailability()
    {
        var numbers = CheckedItems.Select(i => i.Number).ToList();

        SetReplaceAvailability(numbers.Count >= MinProtectorCount ? AreaRepository.CountCombinedAreas(numbers) : null);
    }

    protected override bool Validate()
    {
        List<CombinedProtectorItemViewModel> checkedItems = CheckedItems;

        SetError(nameof(Items), checkedItems.Count >= MinProtectorCount ? null : "Check at least two lightning protectors.");
        SetError(nameof(HxText), ValidateHx(HxText, checkedItems.Count > 0 ? checkedItems.Min(i => i.ProtectorHeightM) : null));

        return !HasErrors;
    }

    protected override OperationResult<string> BuildArea(double hxM) =>
        AreaRepository.BuildCombined(new CombinedProtectionAreaBuildDto
        {
            Numbers = CheckedItems.Select(i => i.Number).ToList(),
            HxM = hxM,
            Reliability = SelectedReliability.Reliability,
            Method = Method.Method,
            RemoveExisting = ReplaceExisting,
        });

    private void SelectAll()
    {
        foreach (CombinedProtectorItemViewModel item in Items)
            item.Restore(item.IsAvailable);

        OnCheckedChanged();
    }

    private void Clear()
    {
        foreach (CombinedProtectorItemViewModel item in Items)
            item.Restore(false);

        OnCheckedChanged();
    }

    private void OnCheckedChanged()
    {
        OnPropertyChanged(nameof(SelectedCountText));
        UpdateReplaceAvailability();
        ValidateIfShown();
    }
}
