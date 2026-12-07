using System.Globalization;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.UI.Infrastructure;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>
/// A row of the protector check list of the combined model, for an active protector. A protector on a layout is listed
/// but cannot be checked.
/// </summary>
public class CombinedProtectorItemViewModel : ObservableObject
{
    private const string Separator = " • ";

    private readonly Action _checkedChanged;
    private bool _isChecked;

    public CombinedProtectorItemViewModel(LightningProtectorListEntry entry, Action checkedChanged)
    {
        _checkedChanged = checkedChanged ?? throw new ArgumentNullException(nameof(checkedChanged));

        LightningProtectorBlockData data = entry.Data;
        var item = new LightningProtectorItemViewModel(entry);
        var isOnLayout = !string.IsNullOrEmpty(entry.LayoutName);

        Number = data.Number;
        NumberText = item.NumberText;
        ProtectorHeightM = LightningProtectorBlockService.GetProtectorHeight(data);
        HeightText = "h = " + LightningProtectorItemViewModel.FormatMeters(ProtectorHeightM) + " m";

        UnavailableReason = isOnLayout
            ? string.Format(CultureInfo.InvariantCulture,
                "Lightning protector #{0} is on layout \"{1}\"; protection areas are built in model space only.", data.Number, entry.LayoutName)
            : "";

        var description = string.Join(Separator, new[] { data.Name?.Trim() ?? "", data.Type?.Trim() ?? "" }.Where(p => p.Length > 0));
        Text = description + (isOnLayout ? " — on a layout" : "");
    }

    public int Number { get; }

    public string NumberText { get; }

    public string Text { get; }

    public double ProtectorHeightM { get; }

    public string HeightText { get; }

    public string UnavailableReason { get; }

    public bool IsAvailable => UnavailableReason.Length == 0;

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if ((IsAvailable || !value) && SetProperty(ref _isChecked, value))
                _checkedChanged();
        }
    }

    /// <summary>Sets the check without reporting the change, for restoring a selection.</summary>
    internal void Restore(bool isChecked)
    {
        _isChecked = isChecked && IsAvailable;
        OnPropertyChanged(nameof(IsChecked));
    }
}
