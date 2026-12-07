using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// The single-wire model of a calculation method page: collects the two suspension points of the wire, hx and reliability,
/// shows the span length, validates the inputs and builds the protection area through the repository.
/// </summary>
public class SingleWireAreaViewModel : ProtectorPairAreaViewModel
{
    private const string NoSpanLength = "—";

    private string _spanLengthText = NoSpanLength;

    public SingleWireAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
        : base(method, protectorRepository, areaRepository, dialogService)
    {
        Refresh();
    }

    public string SpanLengthText
    {
        get => _spanLengthText;
        private set => SetProperty(ref _spanLengthText, value);
    }

    protected override string FirstPosition => "suspension point A";

    protected override string SecondPosition => "suspension point B";

    protected override string SelectFirstMessage => "Select the lightning protector of suspension point A.";

    protected override string SelectSecondMessage => "Select the lightning protector of suspension point B.";

    protected override string SameProtectorsMessage => "Select two different lightning protectors as the suspension points.";

    protected override void OnPairChanged()
    {
        if (SelectedFirst.Number is not int number1 || SelectedSecond.Number is not int number2)
        {
            SpanLengthText = NoSpanLength;
            return;
        }

        OperationResult<double> length = AreaRepository.GetSpanLength(number1, number2);

        SpanLengthText = length.IsSuccess ? LightningProtectorItemViewModel.FormatMeters(length.Result) : NoSpanLength;
    }

    protected override void UpdateReplaceAvailability() =>
        SetReplaceAvailability(SelectedFirst.Number is int number1 && SelectedSecond.Number is int number2
            ? AreaRepository.CountSingleWireAreas(number1, number2)
            : null);

    protected override OperationResult<string> BuildArea(double hxM) =>
        AreaRepository.BuildSingleWire(new SingleWireProtectionAreaBuildDto
        {
            Number1 = SelectedFirst.Number ?? 0,
            Number2 = SelectedSecond.Number ?? 0,
            HxM = hxM,
            Reliability = SelectedReliability.Reliability,
            Method = Method.Method,
            RemoveExisting = ReplaceExisting,
        });
}
