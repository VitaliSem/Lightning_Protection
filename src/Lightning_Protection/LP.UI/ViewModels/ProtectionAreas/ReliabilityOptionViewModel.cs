using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;

namespace LP.UI.ViewModels.ProtectionAreas;

public class ReliabilityOptionViewModel(LightningProtectionReliability reliability)
{
    public LightningProtectionReliability Reliability { get; } = reliability;

    public string Text => ReliabilityHelper.ToValue(Reliability).ToString("0.0##", CultureInfo.InvariantCulture);

    public override string ToString() => Text;
}
