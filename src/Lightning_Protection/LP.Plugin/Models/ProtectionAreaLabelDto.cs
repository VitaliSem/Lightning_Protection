using LP.Core.Enums;

namespace LP.Plugin.Models;

public class ProtectionAreaLabelDto
{
    public string MethodName { get; set; } = string.Empty;
    public string ProtectorName { get; set; } = string.Empty;
    public LightningProtectionReliability Reliability { get; set; }
    public double HxM { get; set; }
    public double RxM { get; set; }
}
