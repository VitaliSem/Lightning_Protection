using System.Globalization;
using System.Windows.Input;
using LP.Core.Interfaces;
using LP.Core.Models.Calculation;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.Services;
using LP.UI.ViewModels.ProtectionAreas.Tabs;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>The page of a calculation method: the calculation model selector and the inputs of the selected model.</summary>
public class CalculationMethodPageViewModel : PageViewModel
{
    private readonly IDialogService _dialogService;
    private ProtectionAreaModelViewModel _selectedModel;
    private string _documentationMessage = "";
    private string _documentationError = "";

    public CalculationMethodPageViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
    {
        Method = method ?? throw new ArgumentNullException(nameof(method));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        DownloadDocumentationCommand = new RelayCommand(DownloadDocumentation,
            () => MethodologyDocumentation.IsAvailable(Method.Method));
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

    public ICommand DownloadDocumentationCommand { get; }

    public string DocumentationMessage => _documentationMessage;

    public bool HasDocumentationMessage => DocumentationMessage.Length > 0;

    public string DocumentationError => _documentationError;

    public bool HasDocumentationError => DocumentationError.Length > 0;

    public override void Refresh() => SelectedModel.Refresh();

    /// <summary>
    /// Asks where to save the documents of the method and writes them there as a zip archive, reporting the saved path or the
    /// reason it failed; a cancelled choice reports nothing.
    /// </summary>
    private void DownloadDocumentation()
    {
        SetDocumentationResult("", "");

        var path = _dialogService.AskArchiveSavePath(MethodologyDocumentation.ArchiveFileName(Method.Method));

        if (string.IsNullOrEmpty(path))
            return;

        var saved = MethodologyDocumentation.Save(Method.Method, path!);

        if (saved.IsSuccess)
            SetDocumentationResult(string.Format(CultureInfo.InvariantCulture, Strings.Method_DocumentationSaved, saved.Result), "");
        else
            SetDocumentationResult("", string.Format(CultureInfo.InvariantCulture, Strings.Method_DocumentationFailed, saved.Message));
    }

    private void SetDocumentationResult(string message, string error)
    {
        if (_documentationMessage != message)
        {
            _documentationMessage = message;
            OnPropertyChanged(nameof(DocumentationMessage));
            OnPropertyChanged(nameof(HasDocumentationMessage));
        }

        if (_documentationError == error) return;

        _documentationError = error;
        OnPropertyChanged(nameof(DocumentationError));
        OnPropertyChanged(nameof(HasDocumentationError));
    }
}
