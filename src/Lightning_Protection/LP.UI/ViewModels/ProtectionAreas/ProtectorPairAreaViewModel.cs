using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Infrastructure;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// A calculation model built from two lightning protectors: collects the pair, each protector hidden from the other
/// selector and refused when picked there, and validates it with hx. A model adds the names of the two positions and its build.
/// </summary>
public abstract class ProtectorPairAreaViewModel : ProtectionAreaModelViewModel
{
    private ProtectorOptionViewModel _selectedFirst = ProtectorOptionViewModel.None;
    private ProtectorOptionViewModel _selectedSecond = ProtectorOptionViewModel.None;

    protected ProtectorPairAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        FirstProtectors = CreateView(() => SelectedSecond);
        SecondProtectors = CreateView(() => SelectedFirst);

        PickFirstCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickFirstProtector));
        PickSecondCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickSecondProtector));
    }

    public ICollectionView FirstProtectors { get; }

    public ICollectionView SecondProtectors { get; }

    public ProtectorOptionViewModel SelectedFirst
    {
        get => _selectedFirst;
        set => Select(ref _selectedFirst, value, SelectedSecond, SecondProtectors, nameof(SelectedFirst));
    }

    public ProtectorOptionViewModel SelectedSecond
    {
        get => _selectedSecond;
        set => Select(ref _selectedSecond, value, SelectedFirst, FirstProtectors, nameof(SelectedSecond));
    }

    public ICommand PickFirstCommand { get; }

    public ICommand PickSecondCommand { get; }

    protected abstract string FirstPosition { get; }

    protected abstract string SecondPosition { get; }

    protected abstract string SelectFirstMessage { get; }

    protected abstract string SelectSecondMessage { get; }

    protected abstract string SameProtectorsMessage { get; }

    public void PickFirstProtector()
    {
        if (PickAvailableProtector() is { } option && IsNotSelectedIn(option, SelectedSecond, SecondPosition))
            SelectedFirst = option;
    }

    public void PickSecondProtector()
    {
        if (PickAvailableProtector() is { } option && IsNotSelectedIn(option, SelectedFirst, FirstPosition))
            SelectedSecond = option;
    }

    protected override IReadOnlyList<int?> GetSelectedNumbers() => [SelectedFirst.Number, SelectedSecond.Number];

    protected override void RestoreSelection(IReadOnlyList<int?> numbers)
    {
        _selectedFirst = FindAvailable(numbers[0]);
        _selectedSecond = FindAvailable(numbers[1]);

        OnPropertyChanged(nameof(SelectedFirst));
        OnPropertyChanged(nameof(SelectedSecond));
        FirstProtectors.Refresh();
        SecondProtectors.Refresh();
        OnPairChanged();
    }

    protected override bool Validate()
    {
        SetError(nameof(SelectedFirst), SelectedFirst.Number.HasValue ? null : SelectFirstMessage);
        SetError(nameof(SelectedSecond), !SelectedSecond.Number.HasValue
            ? SelectSecondMessage
            : SelectedSecond.Number == SelectedFirst.Number
                ? SameProtectorsMessage
                : null);

        double?[] heights = [SelectedFirst.ProtectorHeightM, SelectedSecond.ProtectorHeightM];
        SetError(nameof(HxText), ValidateHx(HxText, heights.Max()));

        return !HasErrors;
    }

    /// <summary>Called when the pair changes, by a selection or by a reload of the list.</summary>
    protected virtual void OnPairChanged()
    {
    }

    private ICollectionView CreateView(Func<ProtectorOptionViewModel> other) =>
        new ListCollectionView(Protectors)
        {
            Filter = o => o is ProtectorOptionViewModel option && (option.Number is null || option.Number != other().Number),
        };

    private void Select(ref ProtectorOptionViewModel field, ProtectorOptionViewModel? value, ProtectorOptionViewModel other,
        ICollectionView otherView, string propertyName)
    {
        if (value is not { IsAvailable: true } || (value.Number.HasValue && value.Number == other.Number))
            return;

        if (!SetProperty(ref field, value, propertyName))
            return;

        otherView.Refresh();
        OnPairChanged();
        UpdateReplaceAvailability();
        ValidateIfShown();
    }

    private bool IsNotSelectedIn(ProtectorOptionViewModel option, ProtectorOptionViewModel other, string otherPosition)
    {
        if (option.Number != other.Number)
            return true;

        SetErrorMessage(string.Format(CultureInfo.InvariantCulture,
            "Lightning protector #{0} is already selected as the {1}. Select another lightning protector.",
            option.Number, otherPosition));
        return false;
    }
}
