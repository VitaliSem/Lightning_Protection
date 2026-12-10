using System.Globalization;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.Services;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>The page of a calculation method: the calculation model selector and the inputs of the selected model.</summary>
public class CalculationMethodPageViewModel : PageViewModel
{
    private ProtectionAreaModelViewModel _selectedModel;

    public CalculationMethodPageViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
    {
        Method = method ?? throw new ArgumentNullException(nameof(method));
        SingleRod = new SingleRodAreaViewModel(method, protectorRepository, areaRepository, dialogService);
        DoubleRod = new DoubleRodAreaViewModel(method, protectorRepository, areaRepository, dialogService);
        SingleWire = new SingleWireAreaViewModel(method, protectorRepository, areaRepository, dialogService);
        Combined = new CombinedAreaViewModel(method, protectorRepository, areaRepository, dialogService);
        _selectedModel = SingleRod;

        foreach (ProtectionAreaModelViewModel model in new ProtectionAreaModelViewModel[] { SingleRod, DoubleRod, SingleWire, Combined })
            model.Built += (_, _) => OnDrawingChanged();
    }

    public CalculationMethodOption Method { get; }

    public string MethodName => DisplayTexts.MethodName(Method);

    public string MethodDescription => DisplayTexts.MethodDescription(Method);

    public override string Title => DisplayTexts.MethodCode(Method);

    public override string Subtitle => string.Format(CultureInfo.InvariantCulture, "{0} · {1}", Method.Country, Method.Year);

    public override string Section => "CalculationMethods";

    public override string SectionCaption => Strings.Methods_SectionCaption;

    public override string IconData => "M4,1.5 H9.5 L12.5,4.5 V14.5 H4 Z M6,7 H11 M6,9.5 H11 M6,12 H9";

    public SingleRodAreaViewModel SingleRod { get; }

    public DoubleRodAreaViewModel DoubleRod { get; }

    public SingleWireAreaViewModel SingleWire { get; }

    public CombinedAreaViewModel Combined { get; }

    public ProtectionAreaModelViewModel SelectedModel
    {
        get => _selectedModel;
        set
        {
            if (!SetProperty(ref _selectedModel, value))
                return;

            OnPropertyChanged(nameof(IsSingleRodSelected));
            OnPropertyChanged(nameof(IsDoubleRodSelected));
            OnPropertyChanged(nameof(IsSingleWireSelected));
            OnPropertyChanged(nameof(IsCombinedSelected));
            value.Refresh();
        }
    }

    public bool IsSingleRodSelected
    {
        get => SelectedModel == SingleRod;
        set
        {
            if (value)
                SelectedModel = SingleRod;
        }
    }

    public bool IsDoubleRodSelected
    {
        get => SelectedModel == DoubleRod;
        set
        {
            if (value)
                SelectedModel = DoubleRod;
        }
    }

    public bool IsSingleWireSelected
    {
        get => SelectedModel == SingleWire;
        set
        {
            if (value)
                SelectedModel = SingleWire;
        }
    }

    public bool IsCombinedSelected
    {
        get => SelectedModel == Combined;
        set
        {
            if (value)
                SelectedModel = Combined;
        }
    }

    public override void Refresh() => SelectedModel.Refresh();
}
