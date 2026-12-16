using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas.Tabs;

/// <summary>
/// A calculation model of a calculation method page: the protector list, hx, reliability and the replace option shared by
/// every model, the outcome messages and the build flow. A model adds its protector selection, validation and build.
/// </summary>
public abstract class ProtectionAreaModelViewModel : ValidatableViewModel
{
    private const LightningProtectionReliability DefaultReliability = LightningProtectionReliability.P0_900;

    private string _hxText = LightningProtectorItemViewModel.FormatMeters(0);
    private ReliabilityOptionViewModel _selectedReliability;
    private bool _replaceExisting;
    private bool _canReplaceExisting;

    private string _errorMessage = "";
    private string _resultMessage = "";
    private bool _isErrorLoadError;

    private bool _showErrors;

    private readonly HashSet<int> _inactiveNumbers = [];

    protected ProtectionAreaModelViewModel(CalculationMethodOption method, ILightningProtectorRepository protectorRepository,
        IProtectionAreaRepository areaRepository, IDialogService dialogService)
    {
        Method = method ?? throw new ArgumentNullException(nameof(method));
        ProtectorRepository = protectorRepository ?? throw new ArgumentNullException(nameof(protectorRepository));
        AreaRepository = areaRepository ?? throw new ArgumentNullException(nameof(areaRepository));
        DialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

        Reliabilities = method.Reliabilities.Select(r => new ReliabilityOptionViewModel(r, method.SelectsZone)).ToList();
        _selectedReliability = Reliabilities.FirstOrDefault(r => r.Reliability == DefaultReliability) ?? Reliabilities[0];

        BuildCommand = new RelayCommand(Build, () => HasProtectorsToSelect);
    }

    protected CalculationMethodOption Method { get; }

    protected ILightningProtectorRepository ProtectorRepository { get; }

    protected IProtectionAreaRepository AreaRepository { get; }

    protected IDialogService DialogService { get; }

    public ObservableCollection<ProtectorOptionViewModel> Protectors { get; } = [ProtectorOptionViewModel.None];

    public string HxText
    {
        get => _hxText;
        set
        {
            if (SetProperty(ref _hxText, value ?? ""))
                ValidateIfShown();
        }
    }

    public string ReliabilityLabel => Method.SelectsZone ? Strings.Method_Zone : Strings.Method_Reliability;

    public IReadOnlyList<ReliabilityOptionViewModel> Reliabilities { get; }

    public ReliabilityOptionViewModel SelectedReliability
    {
        get => _selectedReliability;
        set => SetProperty(ref _selectedReliability, value);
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

    public bool HasProtectorsToSelect => Protectors.Any(o => o != ProtectorOptionViewModel.None && o.IsAvailable);

    public event EventHandler? Built;

    /// <summary>
    /// Reloads the protector list, keeping the selection while its protectors are still available, and re-checks whether
    /// there are areas to replace. A failed load reports its message; the next successful load clears it.
    /// </summary>
    public bool Refresh()
    {
        OperationResult<IReadOnlyList<LightningProtectorListEntry>> loaded = ProtectorRepository.GetAll();

        if (!loaded.IsSuccess)
        {
            SetErrorMessage(loaded.Message ?? Strings.Model_LoadFailed, isLoadError: true);
            return false;
        }

        if (_isErrorLoadError)
            SetErrorMessage("");

        var selectedNumbers = GetSelectedNumbers();

        while (Protectors.Count > 1)
            Protectors.RemoveAt(Protectors.Count - 1);

        _inactiveNumbers.Clear();

        foreach (LightningProtectorListEntry entry in loaded.Result ?? [])
        {
            if (entry.Data.IsActive)
                Protectors.Add(ProtectorOptionViewModel.FromEntry(entry));
            else
                _inactiveNumbers.Add(entry.Data.Number);
        }

        OnProtectorsLoaded(loaded.Result ?? []);
        RestoreSelection(selectedNumbers);
        UpdateReplaceAvailability();
        ValidateIfShown();

        return true;
    }

    /// <summary>Called on every successful reload with all the loaded protectors before the selection is restored.</summary>
    protected virtual void OnProtectorsLoaded(IReadOnlyList<LightningProtectorListEntry> entries)
    {
    }

    protected bool IsInactive(int number) => _inactiveNumbers.Contains(number);

    protected abstract IReadOnlyList<int?> GetSelectedNumbers();

    protected abstract void RestoreSelection(IReadOnlyList<int?> numbers);

    protected abstract void UpdateReplaceAvailability();

    protected abstract bool Validate();

    protected abstract OperationResult<string> BuildArea(double hxM);

    protected ProtectorOptionViewModel FindAvailable(int? number) =>
        Protectors.FirstOrDefault(o => o.Number == number && o.IsAvailable) ?? ProtectorOptionViewModel.None;

    /// <summary>
    /// Picks a protector through the repository and returns its entry. The list is reloaded first, since the drawing may have
    /// changed meanwhile; a failed pick or an unavailable protector reports why and returns null.
    /// </summary>
    protected ProtectorOptionViewModel? PickAvailableProtector()
    {
        OperationResult<int> picked = ProtectorRepository.PickProtector();

        if (!picked.IsSuccess)
        {
            SetErrorMessage(picked.Message ?? "");
            return null;
        }

        if (!Refresh())
            return null;

        ProtectorOptionViewModel? option = Protectors.FirstOrDefault(o => o.Number == picked.Result);

        if (option is null)
        {
            SetErrorMessage(string.Format(CultureInfo.InvariantCulture,
                _inactiveNumbers.Contains(picked.Result)
                    ? Strings.Model_PickedInactive
                    : Strings.Model_PickedNotListed,
                picked.Result));
            return null;
        }

        if (!option.IsAvailable)
        {
            SetErrorMessage(string.Format(CultureInfo.InvariantCulture, Strings.Model_PickedUnavailable, option.UnavailableReason));
            return null;
        }

        SetErrorMessage("");
        return option;
    }

    protected void SetReplaceAvailability(OperationResult<int>? counted)
    {
        if (counted is { IsSuccess: false })
            SetErrorMessage(counted.Message ?? "");

        CanReplaceExisting = counted is { IsSuccess: true, Result: > 0 };
    }

    protected void ValidateIfShown()
    {
        if (_showErrors)
            Validate();
    }

    protected static string? ValidateHx(string text, double? protectorHeightM)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Strings.Model_HxRequired;

        if (!LightningProtectorDialogViewModel.TryParseNumber(text, out var hx))
            return Strings.Model_HxNotNumber;

        if (hx < 0)
            return Strings.Model_HxNegative;

        return hx >= protectorHeightM
            ? string.Format(CultureInfo.InvariantCulture, Strings.Model_HxTooHigh,
                LightningProtectorItemViewModel.FormatMeters(protectorHeightM.Value))
            : null;
    }

    protected void SetErrorMessage(string message, bool isLoadError = false)
    {
        _isErrorLoadError = isLoadError && message.Length > 0;

        if (_errorMessage == message)
            return;

        _errorMessage = message;
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasErrorMessage));
    }

    private void Build()
    {
        _showErrors = true;
        SetErrorMessage("");
        SetResult("");

        if (!Validate())
            return;

        OperationResult<string> built = BuildArea(ParseNumber(HxText));

        if (!built.IsSuccess)
        {
            SetErrorMessage(!string.IsNullOrEmpty(built.Message) ? built.Message : Strings.Model_NotBuilt);
            return;
        }

        SetResult(!string.IsNullOrEmpty(built.Result) ? built.Result : Strings.Model_Built);
        UpdateReplaceAvailability();
        Built?.Invoke(this, EventArgs.Empty);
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
