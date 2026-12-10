using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas.Tabs;

/// <summary>
/// The single-rod model of a calculation method page: collects the protector, hx and reliability, validates them and builds
/// the protection area through the repository.
/// </summary>
public class SingleRodAreaViewModel : ProtectionAreaModelViewModel
{
    private ProtectorOptionViewModel _selectedProtector = ProtectorOptionViewModel.None;

    public SingleRodAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        PickCommand = new RelayCommand(() => DialogService.PickOnDrawing(PickProtector));

        Refresh();
    }

    public ProtectorOptionViewModel SelectedProtector
    {
        get => _selectedProtector;
        set
        {
            if (value is not { IsAvailable: true } || !SetProperty(ref _selectedProtector, value))
                return;

            UpdateReplaceAvailability();
            ValidateIfShown();
        }
    }

    public ICommand PickCommand { get; }

    public void PickProtector()
    {
        if (PickAvailableProtector() is { } option)
            SelectedProtector = option;
    }

    protected override IReadOnlyList<int?> GetSelectedNumbers() => [SelectedProtector.Number];

    protected override void RestoreSelection(IReadOnlyList<int?> numbers)
    {
        _selectedProtector = FindAvailable(numbers[0]);
        OnPropertyChanged(nameof(SelectedProtector));
    }

    protected override void UpdateReplaceAvailability() =>
        SetReplaceAvailability(SelectedProtector.Number is int number ? AreaRepository.CountSingleRodAreas(number) : null);

    protected override bool Validate()
    {
        SetError(nameof(SelectedProtector), SelectedProtector.Number.HasValue ? null : "Select a lightning protector.");
        SetError(nameof(HxText), ValidateHx(HxText, SelectedProtector.ProtectorHeightM));

        return !HasErrors;
    }

    protected override OperationResult<string> BuildArea(double hxM) =>
        AreaRepository.BuildSingleRod(new SingleRodProtectionAreaBuildDto
        {
            Number = SelectedProtector.Number ?? 0,
            HxM = hxM,
            Reliability = SelectedReliability.Reliability,
            Method = Method.Method,
            RemoveExisting = ReplaceExisting,
        });
}
