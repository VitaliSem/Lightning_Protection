using System.Globalization;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Services;
using LP.UI.Localization;
using LP.UI.Resources;
using LP.UI.ViewModels.LightningProtectors;

namespace LP.UI.ViewModels.ProtectionAreas;

/// <summary>An entry of the lightning protector selector of a protection-area dialog; None means no protector is selected.</summary>
public class ProtectorOptionViewModel
{
    private const string Separator = " • ";

    private readonly string? _text;

    private ProtectorOptionViewModel(int? number, string? text, double? protectorHeightM, string unavailableReason)
    {
        Number = number;
        _text = text;
        ProtectorHeightM = protectorHeightM;
        UnavailableReason = unavailableReason;
    }

    // One instance for the whole application, so its text is read in the current UI language every time
    public static ProtectorOptionViewModel None { get; } = new(null, null, null, "");

    /// <summary>
    /// An entry for an active protector of the list; a protector on a layout is listed but cannot be selected,
    /// since protection areas are built in model space only.
    /// </summary>
    public static ProtectorOptionViewModel FromEntry(LightningProtectorListEntry entry)
    {
        LightningProtectorBlockData data = entry.Data;
        var item = new LightningProtectorItemViewModel(entry);
        var heightM = LightningProtectorBlockService.GetProtectorHeight(data);
        var isOnLayout = !string.IsNullOrEmpty(entry.LayoutName);

        var reason = isOnLayout
            ? string.Format(CultureInfo.InvariantCulture, Strings.Model_ProtectorOnLayout,
                data.Number, entry.LayoutName)
            : "";

        var parts = new[]
        {
            item.NumberText,
            data.Name?.Trim() ?? "",
            DisplayTexts.ProtectorType(data.Type),
            string.Format(CultureInfo.InvariantCulture, Strings.Model_ProtectorHeight, LightningProtectorItemViewModel.FormatMeters(heightM)),
            isOnLayout ? Strings.Model_OnLayout : "",
        };
        var text = string.Join(Separator, parts.Where(p => p.Length > 0));

        return new ProtectorOptionViewModel(data.Number, text, heightM, reason);
    }

    public int? Number { get; }

    public string Text => _text ?? Strings.Model_NoProtector;

    public double? ProtectorHeightM { get; }

    public string UnavailableReason { get; }

    public bool IsAvailable => UnavailableReason.Length == 0;

    public override string ToString() => Text;
}
