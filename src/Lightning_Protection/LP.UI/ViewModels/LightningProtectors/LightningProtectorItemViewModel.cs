using System.Globalization;
using LP.Core.Helpers;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.UI.Localization;
using LP.UI.Resources;

namespace LP.UI.ViewModels.LightningProtectors;

public class LightningProtectorItemViewModel(LightningProtectorListEntry entry, int coordinateDecimals = DrawingPrecision.Max)
{
    public const int MetersDecimals = 2;

    public LightningProtectorListEntry Entry { get; } = entry ?? throw new ArgumentNullException(nameof(entry));

    private LightningProtectorBlockData Data => Entry.Data;

    public int Number => Data.Number;

    public string NumberText => "#" + Data.Number.ToString(CultureInfo.InvariantCulture);

    public string Name => Data.Name ?? "";

    public string Title => Data.Title ?? "";

    public string Type => Data.Type ?? "";

    public string TypeText => DisplayTexts.ProtectorType(Data.Type);

    public bool HasType => !string.IsNullOrWhiteSpace(Data.Type);

    public double HeightM => Data.HeightM;

    public string HeightText => FormatMeters(Data.HeightM);

    public double? BaseHeightM => Data.BaseHeightM;

    public string BaseHeightText => Data.BaseHeightM.HasValue ? FormatMeters(Data.BaseHeightM.Value) : "";

    public string Description => Data.Description ?? "";

    public bool HasDescription => !string.IsNullOrWhiteSpace(Data.Description);

    public bool IsActive => Data.IsActive;

    public string StatusText => Data.IsActive ? Strings.Protectors_StatusActive : Strings.Protectors_StatusInactive;

    public string DisplayName => string.IsNullOrWhiteSpace(Data.Name) ? NumberText : $"{NumberText} {Data.Name}";

    public double X => Entry.Position?.X ?? 0;

    public double Y => Entry.Position?.Y ?? 0;

    public string PositionText => FormatCoordinate(X, coordinateDecimals) + "; " + FormatCoordinate(Y, coordinateDecimals);

    public bool IsInPaperSpace => !string.IsNullOrEmpty(Entry.LayoutName);

    public string PositionToolTip =>
        IsInPaperSpace ? string.Format(CultureInfo.InvariantCulture, Strings.Protectors_PaperSpaceToolTip, Entry.LayoutName) : "";

    public string FocusToolTip => string.Format(CultureInfo.InvariantCulture, Strings.Protectors_FocusToolTip, NumberText);

    public static string FormatMeters(double value) => NumberFormatHelper.FormatFixed(value, MetersDecimals);

    public static string FormatCoordinate(double value, int decimals) => NumberFormatHelper.FormatFixed(value, decimals);
}
