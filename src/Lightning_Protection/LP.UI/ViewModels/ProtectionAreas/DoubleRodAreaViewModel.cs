using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// The double-rod model of a calculation method page: collects the two protectors of the pair, hx and reliability, validates
/// them and builds the protection area through the repository.
/// </summary>
public class DoubleRodAreaViewModel : ProtectionAreaModelViewModel
{
    private ProtectorOptionViewModel _selectedFirst = ProtectorOptionViewModel.None;
    private ProtectorOptionViewModel _selectedSecond = ProtectorOptionViewModel.None;

    public DoubleRodAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        FirstProtectors = CreateView(() => SelectedSecond);
        SecondProtectors = CreateView(() => SelectedFirst);

        PickFirstCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickFirstProtector));
        PickSecondCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickSecondProtector));

        Refresh();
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

    public void PickFirstProtector()
    {
        if (PickAvailableProtector() is { } option && IsNotSelectedIn(option, SelectedSecond, "second"))
            SelectedFirst = option;
    }

    public void PickSecondProtector()
    {
        if (PickAvailableProtector() is { } option && IsNotSelectedIn(option, SelectedFirst, "first"))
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
    }

    protected override void UpdateReplaceAvailability() =>
        SetReplaceAvailability(SelectedFirst.Number is int number1 && SelectedSecond.Number is int number2
            ? AreaRepository.CountDoubleRodAreas(number1, number2)
            : null);

    protected override bool Validate()
    {
        SetError(nameof(SelectedFirst), SelectedFirst.Number.HasValue ? null : "Select the first lightning protector.");
        SetError(nameof(SelectedSecond), !SelectedSecond.Number.HasValue
            ? "Select the second lightning protector."
            : SelectedSecond.Number == SelectedFirst.Number
                ? "Select two different lightning protectors."
                : null);

        double?[] heights = [SelectedFirst.ProtectorHeightM, SelectedSecond.ProtectorHeightM];
        SetError(nameof(HxText), ValidateHx(HxText, heights.Max()));

        return !HasErrors;
    }

    protected override OperationResult<string> BuildArea(double hxM) =>
        AreaRepository.BuildDoubleRod(new DoubleRodProtectionAreaBuildDto
        {
            Number1 = SelectedFirst.Number ?? 0,
            Number2 = SelectedSecond.Number ?? 0,
            HxM = hxM,
            Reliability = SelectedReliability.Reliability,
            Method = Method.Method,
            RemoveExisting = ReplaceExisting,
        });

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
        UpdateReplaceAvailability();
        ValidateIfShown();
    }

    private bool IsNotSelectedIn(ProtectorOptionViewModel option, ProtectorOptionViewModel other, string otherPosition)
    {
        if (option.Number != other.Number)
            return true;

        SetErrorMessage(string.Format(CultureInfo.InvariantCulture,
            "Lightning protector #{0} is already selected as the {1} protector. Select another lightning protector.",
            option.Number, otherPosition));
        return false;
    }
}
