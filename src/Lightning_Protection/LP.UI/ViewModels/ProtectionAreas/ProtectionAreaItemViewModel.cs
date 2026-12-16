using System.Globalization;
using LP.Core.Models.Calculation;
using LP.Core.Models.ProtectionAreas;
using LP.UI.Infrastructure;
using LP.UI.Localization;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>A row of the protection areas page: one area built in the drawing, checked for deletion.</summary>
public class ProtectionAreaItemViewModel : ObservableObject
{
    private readonly Action _checkedChanged;
    private bool _isChecked;

    public ProtectionAreaItemViewModel(ProtectionAreaListEntry entry, Action checkedChanged)
    {
        _checkedChanged = checkedChanged ?? throw new ArgumentNullException(nameof(checkedChanged));

        var method = CalculationMethodOption.All.FirstOrDefault(o => o.Method == entry.Method);

        Id = entry.Id;
        Handle = entry.Handle;
        MethodText = method is null ? entry.Method.ToString() : DisplayTexts.MethodName(method);
        KindText = DisplayTexts.AreaKind(entry.Kind);
        ReliabilityText = new ReliabilityOptionViewModel(entry.Reliability, method?.SelectsZone == true).FullText;
        HxText = LightningProtectorItemViewModel.FormatMeters(entry.HxM);
        ProtectorsText = string.Join(", ", entry.Protectors.Select(FormatProtector));
    }

    public string Id { get; }

    public string Handle { get; }

    public string MethodText { get; }

    public string KindText { get; }

    public string ReliabilityText { get; }

    public string HxText { get; }

    public string ProtectorsText { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value))
                _checkedChanged();
        }
    }

    /// <summary>Sets the check without reporting the change, for restoring a selection or checking every row at once.</summary>
    internal void Restore(bool isChecked)
    {
        _isChecked = isChecked;
        OnPropertyChanged(nameof(IsChecked));
    }

    private static string FormatProtector(ProtectionAreaProtectorEntry protector) =>
        string.IsNullOrWhiteSpace(protector.Name)
            ? "#" + protector.Number.ToString(CultureInfo.InvariantCulture)
            : string.Format(CultureInfo.InvariantCulture, "#{0} ({1})", protector.Number, protector.Name.Trim());
}
