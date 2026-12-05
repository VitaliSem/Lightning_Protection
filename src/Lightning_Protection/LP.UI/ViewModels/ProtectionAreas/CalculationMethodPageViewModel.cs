using System.Globalization;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Services;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>The page of a calculation method: the calculation model selector and the inputs of the selected model.</summary>
public class CalculationMethodPageViewModel(
    CalculationMethodOption method,
    ILightningProtectorRepository protectorRepository,
    IProtectionAreaRepository areaRepository,
    IDialogService dialogService)
    : PageViewModel
{
    public CalculationMethodOption Method { get; } = method ?? throw new ArgumentNullException(nameof(method));

    public override string Title => Method.Code;

    public override string Subtitle => string.Format(CultureInfo.InvariantCulture, "{0} · {1}", Method.Country, Method.Year);

    public override string Section => "CALCULATION METHODS";

    public override string IconData => "M4,1.5 H9.5 L12.5,4.5 V14.5 H4 Z M6,7 H11 M6,9.5 H11 M6,12 H9";

    public bool IsSingleRodSelected => true;

    public SingleRodAreaViewModel SingleRod { get; } = new(method, protectorRepository, areaRepository, dialogService);

    public override void Refresh() => SingleRod.Refresh();
}
