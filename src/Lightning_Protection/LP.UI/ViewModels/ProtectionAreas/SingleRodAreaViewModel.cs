using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// The single-rod model of a calculation method page: collects the protector, hx and reliability, validates them and builds
/// the protection area through the repository.
/// </summary>
public class SingleRodAreaViewModel : ValidatableViewModel
{
    private const LightningProtectionReliability DefaultReliability = LightningProtectionReliability.P0_900;

    private readonly CalculationMethodOption _method;
    private readonly ILightningProtectorRepository _protectorRepository;
    private readonly IProtectionAreaRepository _areaRepository;
    private readonly IDialogService _dialogService;

    private ProtectorOptionViewModel _selectedProtector = ProtectorOptionViewModel.None;
    private string _hxText = "0";
    private ReliabilityOptionViewModel _selectedReliability;
    private bool _replaceExisting;
    private bool _canReplaceExisting;

    // Shown under the form: a failed load, pick or build (error) or a successful build (result).
    private string _errorMessage = "";
    private string _resultMessage = "";
    private bool _isErrorLoadError;

    // Errors are shown from the first build on and then follow every change.
    private bool _showErrors;

    // Numbers of the inactive protectors left out of the list, so a pick of one says why it is not selected.
    private readonly HashSet<int> _inactiveNumbers = [];

    public SingleRodAreaViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
    {
        _method = method ?? throw new ArgumentNullException(nameof(method));
        _protectorRepository = protectorRepository ?? throw new ArgumentNullException(nameof(protectorRepository));
        _areaRepository = areaRepository ?? throw new ArgumentNullException(nameof(areaRepository));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

        Reliabilities = method.Reliabilities.Select(r => new ReliabilityOptionViewModel(r)).ToList();
        _selectedReliability = Reliabilities.FirstOrDefault(r => r.Reliability == DefaultReliability) ?? Reliabilities[0];

        BuildCommand = new RelayCommand(Build);
        PickCommand = new RelayCommand(() => _dialogService.PickOnDrawing(PickProtector));

        Refresh();
    }

    public ObservableCollection<ProtectorOptionViewModel> Protectors { get; } = [ProtectorOptionViewModel.None];

    // None is selected by default: a protector has to be chosen explicitly. Unavailable protectors cannot be selected.
    public ProtectorOptionViewModel SelectedProtector
    {
        get => _selectedProtector;
        set
        {
            if (!value.IsAvailable || !SetProperty(ref _selectedProtector, value))
                return;

            UpdateReplaceAvailability();

            if (_showErrors)
                Validate();
        }
    }

    public string HxText
    {
        get => _hxText;
        set
        {
            if (SetProperty(ref _hxText, value ?? "") && _showErrors)
                Validate();
        }
    }

    public IReadOnlyList<ReliabilityOptionViewModel> Reliabilities { get; }

    public ReliabilityOptionViewModel SelectedReliability
    {
        get => _selectedReliability;
        set
        {
            if (true)
                SetProperty(ref _selectedReliability, value);
        }
    }

    public bool ReplaceExisting
    {
        get => _replaceExisting;
        set
        {
            if (CanReplaceExisting || !value)
                SetProperty(ref _replaceExisting, value);
        }
    }

    public bool CanReplaceExisting
    {
        get => _canReplaceExisting;
        private set
        {
            if (!SetProperty(ref _canReplaceExisting, value) || value)
                return;

            _replaceExisting = false;
            OnPropertyChanged(nameof(ReplaceExisting));
        }
    }

    public string ErrorMessage => _errorMessage;

    public bool HasErrorMessage => ErrorMessage.Length > 0;

    public string ResultMessage => _resultMessage;

    public bool HasResultMessage => ResultMessage.Length > 0;

    public ICommand BuildCommand { get; }

    public ICommand PickCommand { get; }

    /// <summary>
    /// Reloads the protector list, keeping the selected protector while it is still available, and re-checks whether
    /// it has areas to replace. A failed load reports its message; the next successful load clears it.
    /// </summary>
    public bool Refresh()
    {
        OperationResult<IReadOnlyList<LightningProtectorListEntry>> loaded = _protectorRepository.GetAll();

        if (!loaded.IsSuccess)
        {
            SetErrorMessage(loaded.Message ?? "The lightning protectors could not be loaded.", isLoadError: true);
            return false;
        }

        if (_isErrorLoadError)
            SetErrorMessage("", isLoadError: false);

        var selectedNumber = SelectedProtector.Number;

        Protectors.Clear();
        Protectors.Add(ProtectorOptionViewModel.None);

        _inactiveNumbers.Clear();

        foreach (LightningProtectorListEntry entry in loaded.Result ?? [])
        {
            if (entry.Data.IsActive)
                Protectors.Add(ProtectorOptionViewModel.FromEntry(entry));
            else
                _inactiveNumbers.Add(entry.Data.Number);
        }

        ProtectorOptionViewModel? kept = Protectors.FirstOrDefault(o => o.Number == selectedNumber && o.IsAvailable);

        _selectedProtector = kept ?? ProtectorOptionViewModel.None;
        OnPropertyChanged(nameof(SelectedProtector));
        UpdateReplaceAvailability();

        if (_showErrors)
            Validate();

        return true;
    }

    /// <summary>
    /// Picks a protector through the repository and selects it. The list is reloaded first, since the drawing may have
    /// changed meanwhile; a failed pick or an unavailable protector keeps the selection and reports why.
    /// </summary>
    public void PickProtector()
    {
        OperationResult<int> picked = _protectorRepository.PickProtector();

        if (!picked.IsSuccess)
        {
            SetErrorMessage(picked.Message ?? "", isLoadError: false);
            return;
        }

        if (!Refresh())
            return;

        ProtectorOptionViewModel? option = Protectors.FirstOrDefault(o => o.Number == picked.Result);

        if (option is null)
        {
            SetErrorMessage(string.Format(CultureInfo.InvariantCulture,
                _inactiveNumbers.Contains(picked.Result)
                    ? "Lightning protector #{0} is inactive. Select another lightning protector."
                    : "Lightning protector #{0} is not in the list.",
                picked.Result), isLoadError: false);
            return;
        }

        if (!option.IsAvailable)
        {
            SetErrorMessage(option.UnavailableReason + " Select another lightning protector.", isLoadError: false);
            return;
        }

        SetErrorMessage("", isLoadError: false);
        SelectedProtector = option;
    }

    private void Build()
    {
        _showErrors = true;
        SetErrorMessage("", isLoadError: false);
        SetResult("");

        if (!Validate() || SelectedProtector.Number is not int number)
            return;

        OperationResult<string> built = _areaRepository.BuildSingleRod(new SingleRodProtectionAreaBuildDto
        {
            Number = number,
            HxM = ParseNumber(HxText),
            Reliability = SelectedReliability.Reliability,
            Method = _method.Method,
            RemoveExisting = ReplaceExisting,
        });

        if (!built.IsSuccess)
        {
            SetErrorMessage(!string.IsNullOrEmpty(built.Message) ? built.Message : "The protection area was not built.", isLoadError: false);
            return;
        }

        SetResult(!string.IsNullOrEmpty(built.Result) ? built.Result : "The protection area was built.");
        UpdateReplaceAvailability();
    }

    /// <summary>Enables replacing only when the selected protector already has a single-rod area.</summary>
    private void UpdateReplaceAvailability()
    {
        if (SelectedProtector.Number is not int number)
        {
            CanReplaceExisting = false;
            return;
        }

        OperationResult<int> counted = _areaRepository.CountSingleRodAreas(number);

        if (!counted.IsSuccess)
            SetErrorMessage(counted.Message ?? "", isLoadError: false);

        CanReplaceExisting = counted is { IsSuccess: true, Result: > 0 };
    }

    private bool Validate()
    {
        SetError(nameof(SelectedProtector), SelectedProtector.Number.HasValue ? null : "Select a lightning protector.");
        SetError(nameof(HxText), ValidateHx(HxText, SelectedProtector.ProtectorHeightM));

        return !HasErrors;
    }

    private static string? ValidateHx(string text, double? protectorHeightM)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "Enter the protected height hx.";

        if (!LightningProtectorDialogViewModel.TryParseNumber(text, out var hx))
            return "hx must be a number.";

        if (hx < 0)
            return "hx must not be negative.";

        return hx >= protectorHeightM
            ? string.Format(CultureInfo.InvariantCulture, "hx must be less than the protector height ({0} m).",
                LightningProtectorItemViewModel.FormatMeters(protectorHeightM.Value))
            : null;
    }

    private void SetErrorMessage(string message, bool isLoadError)
    {
        _isErrorLoadError = isLoadError && message.Length > 0;

        if (_errorMessage == message)
            return;

        _errorMessage = message;
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasErrorMessage));
    }

    private void SetResult(string message)
    {
        if (_resultMessage == message)
            return;

        _resultMessage = message;
        OnPropertyChanged(nameof(ResultMessage));
        OnPropertyChanged(nameof(HasResultMessage));
    }

    private static double ParseNumber(string text) => LightningProtectorDialogViewModel.TryParseNumber(text, out var value) ? value : 0;
}
