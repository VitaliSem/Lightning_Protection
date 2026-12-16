using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.UI.Localization;

namespace LP.UI.ViewModels.ProtectionAreas;

public class ReliabilityOptionViewModel(LightningProtectionReliability reliability, bool isZone = false)
{
    public LightningProtectionReliability Reliability { get; } = reliability;

    public string Text => ReliabilityHelper.ToValue(Reliability).ToString("0.0##", CultureInfo.InvariantCulture);

    public bool IsZone { get; } = isZone && ProtectionZoneHelper.FromReliability(reliability) != ProtectionZoneType.NotSpecified;

    public string Name => IsZone ? DisplayTexts.ProtectionZone(ProtectionZoneHelper.FromReliability(Reliability)) : Text;

    public string Description => IsZone ? "≥ " + Text : "";

    public string FullText => IsZone ? Name + " (" + Description + ")" : Text;

    public override string ToString() => Text;
}
