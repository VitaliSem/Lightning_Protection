using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// The double-rod model of a calculation method page: collects the two protectors of the pair, hx and reliability, validates
/// them and builds the protection area through the repository.
/// </summary>
public class DoubleRodAreaViewModel : ProtectorPairAreaViewModel
{
    public DoubleRodAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        Refresh();
    }

    protected override string FirstPosition => "first protector";

    protected override string SecondPosition => "second protector";

    protected override string SelectFirstMessage => "Select the first lightning protector.";

    protected override string SelectSecondMessage => "Select the second lightning protector.";

    protected override string SameProtectorsMessage => "Select two different lightning protectors.";

    protected override void UpdateReplaceAvailability() =>
        SetReplaceAvailability(SelectedFirst.Number is int number1 && SelectedSecond.Number is int number2
            ? AreaRepository.CountDoubleRodAreas(number1, number2)
            : null);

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
}
